// Copyright 2004-2010 Castle Project - http://www.castleproject.org/
// Licensed under the Apache License, Version 2.0.

namespace NVelocity.Test
{
	using System;
	using System.Collections;
	using System.Collections.Generic;
	using System.IO;
	using App;
	using Exception;
	using global::Commons.Collections;
	using NUnit.Framework;
	using Runtime;
	using Runtime.Log;

	[TestFixture]
	public class LegacyConditionalTestCase
	{
		[Test]
		public void IfElseIfElseAndNestingRenderExactly()
		{
			VelocityContext context = new VelocityContext();
			context.Put("first", false);
			context.Put("second", true);
			context.Put("nested", true);

			Assert.AreEqual(
				"second\n  nested\n",
				Evaluate("#if($first)first\n#elseif($second)second\n#if($nested)  nested\n#else  missed\n#end\n#else fallback\n#end", context));
		}

		[Test]
		public void LegacyTruthinessOnlyTreatsNullAndBooleanFalseAsFalse()
		{
			Assert.AreEqual("F", RenderValue(null));
			Assert.AreEqual("F", RenderValue(false));
			Assert.AreEqual("T", RenderValue(true));
			Assert.AreEqual("T", RenderValue(String.Empty));
			Assert.AreEqual("T", RenderValue("value"));
			Assert.AreEqual("T", RenderValue(0));
			Assert.AreEqual("T", RenderValue(Array.Empty<Object>()));
			Assert.AreEqual("T", RenderValue(new ArrayList()));
			Assert.AreEqual("T", RenderValue(new Hashtable()));
		}

		[Test]
		public void LogicalAndComparisonOperatorsRetainLegacyResults()
		{
			VelocityContext context = new VelocityContext();
			context.Put("truth", true);
			context.Put("falsehood", false);
			context.Put("left", 2);
			context.Put("right", 3);

			String template =
				"#if(!$falsehood)not#end|" +
				"#if($truth && !$falsehood)and#end|" +
				"#if($falsehood || $truth)or#end|" +
				"#if($left == 2)eq#end|" +
				"#if($left != $right)ne#end|" +
				"#if($left < $right)lt#end|" +
				"#if($right > $left)gt#end|" +
				"#if($left <= 2)le#end|" +
				"#if($right >= 3)ge#end";

			Assert.AreEqual("not|and|or|eq|ne|lt|gt|le|ge", Evaluate(template, context));
		}

		[Test]
		public void LogicalOperatorsShortCircuitWithoutEvaluatingRightHandSide()
		{
			ConditionalProbe probe = new ConditionalProbe();
			VelocityContext context = new VelocityContext();
			context.Put("probe", probe);

			Assert.AreEqual(
				"and-short|or-short",
				Evaluate(
					"#if($probe.FalseValue() && $probe.ThrowingValue())bad#else\nand-short#end|" +
					"#if($probe.TrueValue() || $probe.ThrowingValue())or-short#else\nbad#end",
					context));
			Assert.AreEqual(1, probe.FalseCalls);
			Assert.AreEqual(1, probe.TrueCalls);
			Assert.AreEqual(0, probe.ThrowingCalls);
		}

		[Test]
		public void NullRelationalOperandIsFalseAndLegacyRuntimeEmitsNoLogEntry()
		{
			CollectingLogSystem logger = new CollectingLogSystem();
			ExtendedProperties properties = new ExtendedProperties();
			properties.SetProperty(RuntimeConstants.RUNTIME_LOG_LOGSYSTEM, logger);
			VelocityEngine engine = new VelocityEngine();
			engine.Init(properties);

			Assert.AreEqual("fallback", Evaluate(engine, "#if($missing > 0)bad#else\nfallback#end", new VelocityContext(), "legacy-null-comparison"));
			Assert.That(logger.Messages, Is.Empty,
				"RuntimeInstance currently suppresses all logger output; changing that is observable legacy behavior.");
		}

		[Test]
		public void ExceptionFromConditionMethodRetainsLegacyWrapping()
		{
			VelocityContext context = new VelocityContext();
			context.Put("probe", new ConditionalProbe());

			MethodInvocationException exception = Assert.Throws<MethodInvocationException>(
				() => Evaluate("#if($probe.ThrowingValue())bad#end", context, "legacy-condition-error"));

			Assert.AreEqual("ThrowingValue", exception.MethodName);
			Assert.IsInstanceOf<InvalidOperationException>(exception.InnerException);
			Assert.AreEqual("condition probe failure", exception.InnerException.Message);
			Assert.AreEqual(
				"Invocation of method 'ThrowingValue' in  NVelocity.Test.LegacyConditionalTestCase+ConditionalProbe " +
				"threw exception System.InvalidOperationException : condition probe failure",
				exception.Message);
		}

		private static String RenderValue(Object value)
		{
			VelocityContext context = new VelocityContext();
			if (value != null)
			{
				context.Put("value", value);
			}

			return Evaluate("#if($value)T#else\nF#end", context);
		}

		private static String Evaluate(String template, VelocityContext context, String logTag = "legacy-condition")
		{
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			return Evaluate(engine, template, context, logTag);
		}

		private static String Evaluate(VelocityEngine engine, String template, VelocityContext context, String logTag)
		{
			StringWriter writer = new StringWriter();
			Assert.IsTrue(engine.Evaluate(context, writer, logTag, template));
			return writer.ToString();
		}

		private sealed class ConditionalProbe
		{
			public Int32 FalseCalls { get; private set; }
			public Int32 TrueCalls { get; private set; }
			public Int32 ThrowingCalls { get; private set; }

			public Boolean FalseValue()
			{
				FalseCalls++;
				return false;
			}

			public Boolean TrueValue()
			{
				TrueCalls++;
				return true;
			}

			public Boolean ThrowingValue()
			{
				ThrowingCalls++;
				throw new InvalidOperationException("condition probe failure");
			}
		}

		private sealed class CollectingLogSystem : ILogSystem
		{
			public IList<String> Messages { get; } = new List<String>();

			public void Init(IRuntimeServices runtimeServices)
			{
			}

			public void LogVelocityMessage(LogLevel level, String message)
			{
				Messages.Add(level + ":" + message);
			}
		}
	}
}
