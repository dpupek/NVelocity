// Copyright 2004-2010 Castle Project - http://www.castleproject.org/
// Licensed under the Apache License, Version 2.0.

namespace NVelocity.Test
{
	using System;
	using System.Collections;
	using System.Collections.Generic;
	using System.IO;
	using System.Security.Cryptography;
	using System.Text;
	using System.Text.Json;
	using App;
	using Exception;
	using NUnit.Framework;

	[TestFixture]
	public class DownstreamTemplateCompatibilityTestCase
	{
		private const String FixtureDirectory = "downstream/generic";
		private const String InvalidTemplate = "line one\n#if($subscriber.Enabled)missing-end";
		private static readonly String InvalidTemplateExpectedDiagnostic = String.Join(
			Environment.NewLine,
			new[]
			{
				"Encountered \"<EOF>\" at line 2, column 35.",
				"Was expecting one of:",
				"    \"(\" ...",
				"    <RPAREN> ...",
				"    <ESCAPE_DIRECTIVE> ...",
				"    <SET_DIRECTIVE> ...",
				"    \"\\\\\\\\\" ...",
				"    \"\\\\\" ...",
				"    <TEXT> ...",
				"    <SINGLE_LINE_COMMENT> ...",
				"    \"*#\" ...",
				"    \"*#\" ...",
				"    <STRING_LITERAL> ...",
				"    <END> ...",
				"    \"if\" ...",
				"    \"elseif\" ...",
				"    <ELSE_DIRECTIVE> ...",
				"    \"stop\" ...",
				"    <NUMBER_LITERAL> ...",
				"    <WORD> ...",
				"    <IDENTIFIER> ...",
				"    <DOT> ...",
				"    \"{\" ...",
				"    \"}\" ...",
				"    "
			});

		[Test]
		public void FixtureManifestHashesMatchCommittedFiles()
		{
			#region Arrange
			String manifestPath = GetFixturePath("manifest.json");
			#endregion

			#region Initial Assert
			Assert.That(File.Exists(manifestPath), Is.True, "The immutable fixture manifest must be copied to the test output.");
			Assert.That(new FileInfo(manifestPath).Length, Is.GreaterThan(0));
			#endregion

			#region Act
			FixtureManifest manifest = JsonSerializer.Deserialize<FixtureManifest>(File.ReadAllText(manifestPath));
			List<FixtureHashResult> results = new List<FixtureHashResult>();
			foreach (FixtureManifestEntry entry in manifest?.Files ?? new List<FixtureManifestEntry>())
			{
				String fixturePath = GetFixturePath(entry.Path);
				String actualHash = File.Exists(fixturePath) ? ComputeSha256(fixturePath) : null;
				results.Add(new FixtureHashResult(entry, fixturePath, actualHash));
			}
			#endregion

			#region Assert
			Assert.That(manifest, Is.Not.Null);
			Assert.That(manifest.Files, Has.Count.EqualTo(5));
			foreach (FixtureHashResult result in results)
			{
				Assert.That(File.Exists(result.FixturePath), Is.True, "Missing fixture: " + result.Entry.Path);
				Assert.That(result.ActualHash, Is.EqualTo(result.Entry.Sha256), "Fixture changed without a reviewed manifest update: " + result.Entry.Path);
				Assert.That(result.Entry.Purpose, Is.Not.Empty, "Every immutable fixture needs a documented purpose.");
			}
			#endregion
		}

		[Test]
		public void DeepReferenceFixtureRendersExpectedOutputByteForByte()
		{
			#region Arrange
			String templatePath = GetFixturePath("deep-reference.vtl");
			String expectedPath = GetFixturePath("deep-reference.expected");
			VelocityContext context = CreateDeepReferenceContext();
			#endregion

			#region Initial Assert
			Assert.That(File.Exists(templatePath), Is.True, "The template fixture must be copied to the test output.");
			Assert.That(File.Exists(expectedPath), Is.True, "The independent expected-output fixture must be copied to the test output.");
			Assert.That(context.ContainsKey("account"), Is.True, "The representative root object must be present.");
			#endregion

			#region Act
			EvaluationResult result = Evaluate(File.ReadAllText(templatePath), context, EvaluationInput.String);
			Byte[] expectedBytes = File.ReadAllBytes(expectedPath);
			Byte[] actualBytes = Encoding.UTF8.GetBytes(result.Output);
			#endregion

			#region Assert
			Assert.That(result.Success, Is.True);
			CollectionAssert.AreEqual(expectedBytes, actualBytes, "Rendered UTF-8 output, including whitespace and line endings, changed.");
			Assert.That(result.Output, Does.Not.Contain("$"), "A populated fixture must not leave unresolved references.");
			#endregion
		}

		[Test]
		public void TimeValueFixtureRendersExpectedJsonTextByteForByte()
		{
			#region Arrange
			String templatePath = GetFixturePath("time-values.vtl");
			String expectedPath = GetFixturePath("time-values.expected");
			VelocityContext context = CreateTimeValueContext();
			#endregion

			#region Initial Assert
			Assert.That(File.Exists(templatePath), Is.True, "The time-value template fixture must be copied to the test output.");
			Assert.That(File.Exists(expectedPath), Is.True, "The exact JSON baseline must be copied to the test output.");
			Assert.That(context.ContainsKey("event"), Is.True, "The deterministic event root must be present.");
			#endregion

			#region Act
			EvaluationResult result = Evaluate(File.ReadAllText(templatePath), context, EvaluationInput.String);
			Byte[] expectedBytes = File.ReadAllBytes(expectedPath);
			Byte[] actualBytes = Encoding.UTF8.GetBytes(result.Output);
			#endregion

			#region Assert
			Assert.That(result.Success, Is.True);
			CollectionAssert.AreEqual(expectedBytes, actualBytes, "The exact JSON text changed.");
			Assert.That(result.Output, Does.Not.Contain("$"), "The populated JSON fixture must not leave unresolved references.");
			#endregion
		}

		[TestCase(true, 2, "Name=Ada|Role=Administrator|GroupCount=2|active|Groups=North,West,")]
		[TestCase(false, 0, "Name=Ada|Role=Administrator|GroupCount=0| inactive|Groups=")]
		[TestCase(true, 1, "Name=Ada|Role=Administrator|GroupCount=1|active|Groups=North,")]
		public void ControlFlowFixtureRendersExpectedOutputAndInvocationCounts(
			Boolean enabled,
			Int32 groupCount,
			String expected)
		{
			#region Arrange
			String templatePath = GetFixturePath("control-flow.vtl");
			CountingSubscriber subscriber = CreateSubscriber(enabled, groupCount);
			VelocityContext context = new VelocityContext();
			context.Put("subscriber", subscriber);
			#endregion

			#region Initial Assert
			Assert.That(File.Exists(templatePath), Is.True, "The control-flow template fixture must be copied to the test output.");
			Assert.That(subscriber.GroupsValue.Count, Is.EqualTo(groupCount));
			Assert.That(subscriber.TotalGetterCalls, Is.Zero, "Fixture setup must not consume observable getters.");
			#endregion

			#region Act
			EvaluationResult result = Evaluate(File.ReadAllText(templatePath), context, EvaluationInput.String);
			#endregion

			#region Assert
			Assert.That(result.Success, Is.True);
			Assert.That(result.Output, Is.EqualTo(expected));
			Assert.That(subscriber.NameCalls, Is.EqualTo(1));
			Assert.That(subscriber.ProfileCalls, Is.EqualTo(1));
			Assert.That(subscriber.EnabledCalls, Is.EqualTo(1));
			Assert.That(subscriber.GroupsCalls, Is.EqualTo(2), "The template reads Groups once for Count and once for foreach.");
			#endregion
		}

		[Test]
		public void ControlFlowFixtureRendersIdenticallyAcrossEvaluateOverloads()
		{
			#region Arrange
			String templatePath = GetFixturePath("control-flow.vtl");
			String template = File.ReadAllText(templatePath);
			const String expected = "Name=Ada|Role=Administrator|GroupCount=2|active|Groups=North,West,";
			CountingSubscriber stringSubscriber = CreateSubscriber(true, 2);
			CountingSubscriber readerSubscriber = CreateSubscriber(true, 2);
			CountingSubscriber streamSubscriber = CreateSubscriber(true, 2);
			VelocityContext stringContext = CreateSubscriberContext(stringSubscriber);
			VelocityContext readerContext = CreateSubscriberContext(readerSubscriber);
			VelocityContext streamContext = CreateSubscriberContext(streamSubscriber);
			#endregion

			#region Initial Assert
			Assert.That(File.Exists(templatePath), Is.True, "The template fixture must be copied to the test output.");
			Assert.That(template, Does.Contain("#if"));
			Assert.That(template, Does.Contain("#foreach"));
			Assert.That(stringSubscriber.TotalGetterCalls, Is.Zero);
			Assert.That(readerSubscriber.TotalGetterCalls, Is.Zero);
			Assert.That(streamSubscriber.TotalGetterCalls, Is.Zero);
			#endregion

			#region Act
			EvaluationResult stringResult = Evaluate(template, stringContext, EvaluationInput.String);
			EvaluationResult readerResult = Evaluate(template, readerContext, EvaluationInput.TextReader);
			EvaluationResult streamResult = Evaluate(template, streamContext, EvaluationInput.Stream);
			#endregion

			#region Assert
			Assert.That(stringResult.Success, Is.True);
			Assert.That(readerResult.Success, Is.True);
			Assert.That(streamResult.Success, Is.True);
			Assert.That(stringResult.Output, Is.EqualTo(expected));
			Assert.That(readerResult.Output, Is.EqualTo(expected));
			Assert.That(streamResult.Output, Is.EqualTo(expected));
			AssertSubscriberGetterCounts(stringSubscriber, "string");
			AssertSubscriberGetterCounts(readerSubscriber, "TextReader");
			AssertSubscriberGetterCounts(streamSubscriber, "Stream");
			#endregion
		}

		[Test]
		public void MissingDeepReferencesPreserveExactLegacyOutput()
		{
			#region Arrange
			const String template =
				"root=$missing.Account|" +
				"middle=$account.Missing.Name|" +
				"null=$account.Organization.Parent.Name|" +
				"map=$account.Profile.Attributes.absent.Value";
			const String expected =
				"root=$missing.Account|" +
				"middle=$account.Missing.Name|" +
				"null=$account.Organization.Parent.Name|" +
				"map=$account.Profile.Attributes.absent.Value";
			VelocityContext context = CreateDeepReferenceContext();
			#endregion

			#region Initial Assert
			Assert.That(context.ContainsKey("missing"), Is.False, "The missing-root branch must remain absent.");
			Assert.That(((AccountRecord) context.Get("account")).Organization.Parent, Is.Null, "The null-intermediate branch must remain null.");
			#endregion

			#region Act
			EvaluationResult result = Evaluate(template, context, EvaluationInput.String);
			#endregion

			#region Assert
			Assert.That(result.Success, Is.True);
			Assert.That(result.Output, Is.EqualTo(expected));
			#endregion
		}

		[Test]
		public void InvalidTemplateHasIdenticalFailureAcrossEvaluateOverloads()
		{
			#region Arrange
			VelocityContext stringContext = new VelocityContext();
			VelocityContext readerContext = new VelocityContext();
			VelocityContext streamContext = new VelocityContext();
			CountingSubscriber stringSubscriber = CreateSubscriber(true, 1);
			CountingSubscriber readerSubscriber = CreateSubscriber(true, 1);
			CountingSubscriber streamSubscriber = CreateSubscriber(true, 1);
			stringContext.Put("subscriber", stringSubscriber);
			readerContext.Put("subscriber", readerSubscriber);
			streamContext.Put("subscriber", streamSubscriber);
			#endregion

			#region Initial Assert
			Assert.That(InvalidTemplate, Does.Contain("#if"));
			Assert.That(InvalidTemplate, Does.Not.Contain("#end"));
			Assert.That(stringSubscriber.TotalGetterCalls, Is.Zero, "Parsing must fail before evaluating string-input getters.");
			Assert.That(readerSubscriber.TotalGetterCalls, Is.Zero, "Parsing must fail before evaluating reader-input getters.");
			Assert.That(streamSubscriber.TotalGetterCalls, Is.Zero, "Parsing must fail before evaluating stream-input getters.");
			#endregion

			#region Act
			EvaluationFailure stringFailure = CaptureParseFailure(InvalidTemplate, stringContext, EvaluationInput.String);
			EvaluationFailure readerFailure = CaptureParseFailure(InvalidTemplate, readerContext, EvaluationInput.TextReader);
			EvaluationFailure streamFailure = CaptureParseFailure(InvalidTemplate, streamContext, EvaluationInput.Stream);
			#endregion

			#region Assert
			Assert.That(stringFailure.Exception, Is.TypeOf<ParseErrorException>());
			Assert.That(readerFailure.Exception, Is.TypeOf<ParseErrorException>());
			Assert.That(streamFailure.Exception, Is.TypeOf<ParseErrorException>());
			Assert.That(stringFailure.Exception.Message, Is.EqualTo(InvalidTemplateExpectedDiagnostic));
			Assert.That(readerFailure.Exception.Message, Is.EqualTo(InvalidTemplateExpectedDiagnostic));
			Assert.That(streamFailure.Exception.Message, Is.EqualTo(InvalidTemplateExpectedDiagnostic));
			Assert.That(stringFailure.Output, Is.Empty);
			Assert.That(readerFailure.Output, Is.Empty);
			Assert.That(streamFailure.Output, Is.Empty);
			Assert.That(stringSubscriber.TotalGetterCalls, Is.Zero, "A string parse failure must not evaluate references.");
			Assert.That(readerSubscriber.TotalGetterCalls, Is.Zero, "A reader parse failure must not evaluate references.");
			Assert.That(streamSubscriber.TotalGetterCalls, Is.Zero, "A stream parse failure must not evaluate references.");
			#endregion
		}

		private static String GetFixturePath(String fileName)
		{
			return Path.Combine(
				TemplateTest.FILE_RESOURCE_LOADER_PATH,
				FixtureDirectory.Replace('/', Path.DirectorySeparatorChar),
				fileName);
		}

		private static VelocityContext CreateDeepReferenceContext()
		{
			Hashtable attributes = new Hashtable
			{
				["color"] = new AttributeRecord("Preferred color", "Blue")
			};
			Hashtable groups = new Hashtable
			{
				["primary"] = new GroupRecord("Editors"),
				["secondary"] = new GroupRecord("Reviewers")
			};

			AccountRecord account = new AccountRecord(
				"A-100",
				new OrganizationRecord("Northwind Training", null),
				new ProfileRecord(attributes),
				groups,
				new EnrollmentRecord(
					new CourseRecord(
						new SectionRecord(
							new AssignmentRecord(
								new StatusRecord("Complete"))))));

			VelocityContext context = new VelocityContext();
			context.Put("account", account);
			return context;
		}

		private static VelocityContext CreateTimeValueContext()
		{
			TimestampRecord timestamp = new TimestampRecord(
				"Thursday, January 11, 2057 12:00 AM",
				"Thursday, January 11, 2057 12:00 AM UTC",
				"1/11/2057",
				"1/11/2057 12:00 AM",
				"2057-01-11",
				"UTC");
			VelocityContext context = new VelocityContext();
			context.Put("event", new EventRecord(timestamp));
			return context;
		}

		private static CountingSubscriber CreateSubscriber(Boolean enabled, Int32 groupCount)
		{
			List<String> groups = new List<String>();
			if (groupCount >= 1)
			{
				groups.Add("North");
			}
			if (groupCount >= 2)
			{
				groups.Add("West");
			}

			return new CountingSubscriber("Ada", enabled, new SubscriberProfile("Administrator"), groups);
		}

		private static VelocityContext CreateSubscriberContext(CountingSubscriber subscriber)
		{
			VelocityContext context = new VelocityContext();
			context.Put("subscriber", subscriber);
			return context;
		}

		private static void AssertSubscriberGetterCounts(CountingSubscriber subscriber, String inputName)
		{
			Assert.That(subscriber.NameCalls, Is.EqualTo(1), inputName + " input changed Name evaluation count.");
			Assert.That(subscriber.ProfileCalls, Is.EqualTo(1), inputName + " input changed Profile evaluation count.");
			Assert.That(subscriber.EnabledCalls, Is.EqualTo(1), inputName + " input changed Enabled evaluation count.");
			Assert.That(subscriber.GroupsCalls, Is.EqualTo(2), inputName + " input changed Groups evaluation count.");
		}

		private static EvaluationResult Evaluate(String template, VelocityContext context, EvaluationInput input)
		{
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			StringWriter writer = new StringWriter();
			Boolean success;

			switch (input)
			{
				case EvaluationInput.String:
					success = engine.Evaluate(context, writer, "downstream-string", template);
					break;
				case EvaluationInput.TextReader:
					using (StringReader reader = new StringReader(template))
					{
						success = engine.Evaluate(context, writer, "downstream-reader", reader);
					}
					break;
				case EvaluationInput.Stream:
					using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(template)))
					{
#pragma warning disable 618
						success = engine.Evaluate(context, writer, "downstream-stream", stream);
#pragma warning restore 618
					}
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(input));
			}

			return new EvaluationResult(success, writer.ToString());
		}

		private static EvaluationFailure CaptureParseFailure(String template, VelocityContext context, EvaluationInput input)
		{
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			StringWriter writer = new StringWriter();

			try
			{
				switch (input)
				{
					case EvaluationInput.String:
						engine.Evaluate(context, writer, "downstream-invalid-string", template);
						break;
					case EvaluationInput.TextReader:
						using (StringReader reader = new StringReader(template))
						{
							engine.Evaluate(context, writer, "downstream-invalid-reader", reader);
						}
						break;
					case EvaluationInput.Stream:
						using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(template)))
						{
#pragma warning disable 618
							engine.Evaluate(context, writer, "downstream-invalid-stream", stream);
#pragma warning restore 618
						}
						break;
					default:
						throw new ArgumentOutOfRangeException(nameof(input));
				}

				return new EvaluationFailure(null, writer.ToString());
			}
			catch (ParseErrorException exception)
			{
				return new EvaluationFailure(exception, writer.ToString());
			}
		}

		private static String ComputeSha256(String path)
		{
			using (SHA256 sha256 = SHA256.Create())
			using (FileStream stream = File.OpenRead(path))
			{
				return BitConverter.ToString(sha256.ComputeHash(stream)).Replace("-", String.Empty);
			}
		}

		private enum EvaluationInput
		{
			String,
			TextReader,
			Stream
		}

		private sealed class EvaluationResult
		{
			public EvaluationResult(Boolean success, String output)
			{
				Success = success;
				Output = output;
			}

			public Boolean Success { get; }
			public String Output { get; }
		}

		private sealed class EvaluationFailure
		{
			public EvaluationFailure(ParseErrorException exception, String output)
			{
				Exception = exception;
				Output = output;
			}

			public ParseErrorException Exception { get; }
			public String Output { get; }
		}

		private sealed class FixtureManifest
		{
			public List<FixtureManifestEntry> Files { get; set; }
		}

		private sealed class FixtureManifestEntry
		{
			public String Path { get; set; }
			public String Purpose { get; set; }
			public String Sha256 { get; set; }
		}

		private sealed class FixtureHashResult
		{
			public FixtureHashResult(FixtureManifestEntry entry, String fixturePath, String actualHash)
			{
				Entry = entry;
				FixturePath = fixturePath;
				ActualHash = actualHash;
			}

			public String ActualHash { get; }
			public FixtureManifestEntry Entry { get; }
			public String FixturePath { get; }
		}

		private sealed class AccountRecord
		{
			public AccountRecord(String id, OrganizationRecord organization, ProfileRecord profile, Hashtable groups, EnrollmentRecord enrollment)
			{
				Id = id;
				Organization = organization;
				Profile = profile;
				Groups = groups;
				Enrollment = enrollment;
			}

			public String Id { get; }
			public OrganizationRecord Organization { get; }
			public ProfileRecord Profile { get; }
			public Hashtable Groups { get; }
			public EnrollmentRecord Enrollment { get; }
		}

		private sealed class OrganizationRecord
		{
			public OrganizationRecord(String name, OrganizationRecord parent)
			{
				Name = name;
				Parent = parent;
			}

			public String Name { get; }
			public OrganizationRecord Parent { get; }
		}

		private sealed class ProfileRecord
		{
			public ProfileRecord(Hashtable attributes)
			{
				Attributes = attributes;
			}

			public Hashtable Attributes { get; }
		}

		private sealed class AttributeRecord
		{
			public AttributeRecord(String description, String value)
			{
				Description = description;
				Value = value;
			}

			public String Description { get; }
			public String Value { get; }
		}

		private sealed class GroupRecord
		{
			public GroupRecord(String name)
			{
				Name = name;
			}

			public String Name { get; }
		}

		private sealed class EnrollmentRecord
		{
			public EnrollmentRecord(CourseRecord course)
			{
				Course = course;
			}

			public CourseRecord Course { get; }
		}

		private sealed class CourseRecord
		{
			public CourseRecord(SectionRecord section)
			{
				Section = section;
			}

			public SectionRecord Section { get; }
		}

		private sealed class SectionRecord
		{
			public SectionRecord(AssignmentRecord assignment)
			{
				Assignment = assignment;
			}

			public AssignmentRecord Assignment { get; }
		}

		private sealed class AssignmentRecord
		{
			public AssignmentRecord(StatusRecord status)
			{
				Status = status;
			}

			public StatusRecord Status { get; }
		}

		private sealed class StatusRecord
		{
			public StatusRecord(String label)
			{
				Label = label;
			}

			public String Label { get; }
		}

		private sealed class EventRecord
		{
			public EventRecord(TimestampRecord timestamp)
			{
				Timestamp = timestamp;
			}

			public TimestampRecord Timestamp { get; }
		}

		private sealed class TimestampRecord
		{
			public TimestampRecord(
				String fullDate,
				String fullDateWithZone,
				String shortDate,
				String shortDateTime,
				String simpleDate,
				String timeZoneAbbreviation)
			{
				FullDate = fullDate;
				FullDateWithZone = fullDateWithZone;
				ShortDate = shortDate;
				ShortDateTime = shortDateTime;
				SimpleDate = simpleDate;
				TimeZoneAbbreviation = timeZoneAbbreviation;
			}

			public String FullDate { get; }
			public String FullDateWithZone { get; }
			public String ShortDate { get; }
			public String ShortDateTime { get; }
			public String SimpleDate { get; }
			public String TimeZoneAbbreviation { get; }
		}

		private sealed class CountingSubscriber
		{
			private readonly Boolean enabled;
			private readonly List<String> groups;
			private readonly String name;
			private readonly SubscriberProfile profile;

			public CountingSubscriber(String name, Boolean enabled, SubscriberProfile profile, List<String> groups)
			{
				this.name = name;
				this.enabled = enabled;
				this.profile = profile;
				this.groups = groups;
			}

			public Int32 EnabledCalls { get; private set; }
			public Int32 GroupsCalls { get; private set; }
			public Int32 NameCalls { get; private set; }
			public Int32 ProfileCalls { get; private set; }
			public List<String> GroupsValue => groups;
			public Int32 TotalGetterCalls => EnabledCalls + GroupsCalls + NameCalls + ProfileCalls;

			public Boolean Enabled
			{
				get
				{
					EnabledCalls++;
					return enabled;
				}
			}

			public List<String> Groups
			{
				get
				{
					GroupsCalls++;
					return groups;
				}
			}

			public String Name
			{
				get
				{
					NameCalls++;
					return name;
				}
			}

			public SubscriberProfile Profile
			{
				get
				{
					ProfileCalls++;
					return profile;
				}
			}
		}

		private sealed class SubscriberProfile
		{
			public SubscriberProfile(String role)
			{
				Role = role;
			}

			public String Role { get; }
		}
	}
}
