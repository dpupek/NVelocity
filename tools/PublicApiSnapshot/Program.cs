using System.Globalization;
using System.Reflection;
using System.Text;
using NVelocity.App;

if (args.Length == 1 && args[0] == "--print")
{
	Console.Write(ApiSnapshot.Create(typeof(VelocityEngine).Assembly));
	return 0;
}

if (args.Length != 2 || (args[0] != "--verify" && args[0] != "--update"))
{
	Console.Error.WriteLine("Usage: PublicApiSnapshot --print | (--verify|--update) <baseline-path>");
	return 2;
}

String baselinePath = Path.GetFullPath(args[1]);
String snapshot = ApiSnapshot.Create(typeof(VelocityEngine).Assembly);

if (args[0] == "--update")
{
	Directory.CreateDirectory(Path.GetDirectoryName(baselinePath)!);
	File.WriteAllText(baselinePath, snapshot, new UTF8Encoding(false));
	Console.WriteLine($"Updated public API baseline: {baselinePath}");
	return 0;
}

if (!File.Exists(baselinePath))
{
	Console.Error.WriteLine($"Public API baseline does not exist: {baselinePath}");
	return 1;
}

String expected = File.ReadAllText(baselinePath).Replace("\r\n", "\n");
if (expected == snapshot)
{
	Console.WriteLine($"Public API matches {baselinePath}");
	return 0;
}

String actualPath = baselinePath + ".actual";
File.WriteAllText(actualPath, snapshot, new UTF8Encoding(false));
Console.Error.WriteLine("Public API differs from the checked-in baseline.");
Console.Error.WriteLine($"Expected: {baselinePath}");
Console.Error.WriteLine($"Actual:   {actualPath}");
return 1;

internal static class ApiSnapshot
{
	public static String Create(Assembly assembly)
	{
		List<String> lines = new List<String>();
		foreach (Type type in assembly.GetExportedTypes().OrderBy(type => type.FullName, StringComparer.Ordinal))
		{
			String owner = FormatTypeName(type);
			lines.Add(FormatType(type));

			BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
			foreach (ConstructorInfo constructor in type.GetConstructors(flags))
			{
				lines.Add($"member {owner} :: ctor {FormatParameters(constructor.GetParameters())}");
			}

			foreach (FieldInfo field in type.GetFields(flags))
			{
				String modifiers = field.IsLiteral ? "const " : field.IsStatic ? field.IsInitOnly ? "static readonly " : "static " : field.IsInitOnly ? "readonly " : String.Empty;
				String value = field.IsLiteral ? $" = {FormatConstantValue(field.GetRawConstantValue())}" : String.Empty;
				lines.Add($"member {owner} :: field {modifiers}{FormatTypeName(field.FieldType)} {field.Name}{value}");
			}

			foreach (PropertyInfo property in type.GetProperties(flags))
			{
				MethodInfo? accessor = property.GetMethod ?? property.SetMethod;
				String modifier = accessor?.IsStatic == true ? "static " : String.Empty;
				String access = $"{(property.GetMethod?.IsPublic == true ? "get;" : String.Empty)}{(property.SetMethod?.IsPublic == true ? "set;" : String.Empty)}";
				String index = property.GetIndexParameters().Length == 0 ? property.Name : $"this{FormatParameters(property.GetIndexParameters())}";
				lines.Add($"member {owner} :: property {modifier}{FormatTypeName(property.PropertyType)} {index} {{{access}}}");
			}

			foreach (EventInfo eventInfo in type.GetEvents(flags))
			{
				MethodInfo? accessor = eventInfo.AddMethod ?? eventInfo.RemoveMethod;
				String modifier = accessor?.IsStatic == true ? "static " : String.Empty;
				lines.Add($"member {owner} :: event {modifier}{FormatTypeName(eventInfo.EventHandlerType!)} {eventInfo.Name}");
			}

			foreach (MethodInfo method in type.GetMethods(flags).Where(method => !method.IsSpecialName))
			{
				String modifier = method.IsStatic ? "static " : method.IsAbstract ? "abstract " : method.IsVirtual && !method.IsFinal ? "virtual " : String.Empty;
				String genericArguments = method.IsGenericMethodDefinition
					? $"<{String.Join(",", method.GetGenericArguments().Select(argument => argument.Name))}>"
					: String.Empty;
				lines.Add($"member {owner} :: method {modifier}{FormatTypeName(method.ReturnType)} {method.Name}{genericArguments}{FormatParameters(method.GetParameters())}");
			}
		}

		lines.Sort(StringComparer.Ordinal);
		return String.Join("\n", lines) + "\n";
	}

	private static String FormatType(Type type)
	{
		String kind = type.IsInterface ? "interface" : type.IsEnum ? "enum" : type.IsValueType ? "struct" : type.IsDelegate() ? "delegate" : "class";
		String modifiers = type.IsAbstract && type.IsSealed ? "static " : type.IsAbstract && !type.IsInterface ? "abstract " : type.IsSealed && !type.IsValueType ? "sealed " : String.Empty;
		List<Type> contracts = new List<Type>();
		if (type.BaseType != null && type.BaseType != typeof(Object) && !type.IsEnum && !type.IsValueType)
		{
			contracts.Add(type.BaseType);
		}
		contracts.AddRange(GetDirectInterfaces(type).OrderBy(FormatTypeName, StringComparer.Ordinal));
		String inheritance = contracts.Count == 0
			? String.Empty
			: $" : {String.Join(",", contracts.Select(FormatTypeName))}";
		return $"type {modifiers}{kind} {FormatTypeName(type)}{inheritance}";
	}

	private static IEnumerable<Type> GetDirectInterfaces(Type type)
	{
		HashSet<Type> inheritedByBaseType = new HashSet<Type>(type.BaseType?.GetInterfaces() ?? Type.EmptyTypes);
		Type[] candidates = type.GetInterfaces()
			.Where(interfaceType => !inheritedByBaseType.Contains(interfaceType))
			.ToArray();

		return candidates.Where(candidate => !candidates.Any(other =>
			other != candidate && other.GetInterfaces().Contains(candidate)));
	}

	private static String FormatConstantValue(Object? value)
	{
		if (value == null)
		{
			return "null";
		}
		if (value is String text)
		{
			return $"\"{EscapeString(text)}\"";
		}
		if (value is Char character)
		{
			return $"'{EscapeString(character.ToString())}'";
		}
		if (value is Boolean boolean)
		{
			return boolean ? "true" : "false";
		}

		return value is IFormattable formattable
			? formattable.ToString(null, CultureInfo.InvariantCulture)
			: value.ToString()!;
	}

	private static String EscapeString(String value)
	{
		StringBuilder result = new StringBuilder(value.Length);
		foreach (Char character in value)
		{
			result.Append(character switch
			{
				'\\' => "\\\\",
				'\"' => "\\\"",
				'\'' => "\\'",
				'\r' => "\\r",
				'\n' => "\\n",
				'\t' => "\\t",
				_ when Char.IsControl(character) => $"\\u{(Int32) character:x4}",
				_ => character.ToString()
			});
		}
		return result.ToString();
	}

	private static String FormatParameters(IEnumerable<ParameterInfo> parameters)
	{
		return $"({String.Join(",", parameters.Select(parameter => $"{FormatTypeName(parameter.ParameterType)} {parameter.Name}"))})";
	}

	private static String FormatTypeName(Type type)
	{
		if (type.IsByRef)
		{
			return FormatTypeName(type.GetElementType()!) + "&";
		}
		if (type.IsArray)
		{
			return FormatTypeName(type.GetElementType()!) + $"[{new String(',', type.GetArrayRank() - 1)}]";
		}
		if (type.IsGenericParameter)
		{
			return type.Name;
		}
		if (!type.IsGenericType)
		{
			return type.FullName ?? type.Name;
		}

		String name = (type.GetGenericTypeDefinition().FullName ?? type.Name);
		Int32 tick = name.IndexOf('`');
		if (tick >= 0)
		{
			name = name.Substring(0, tick);
		}
		return $"{name}<{String.Join(",", type.GetGenericArguments().Select(FormatTypeName))}>";
	}

	private static Boolean IsDelegate(this Type type)
	{
		return typeof(MulticastDelegate).IsAssignableFrom(type.BaseType);
	}
}
