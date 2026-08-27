// Copyright 2004-2010 Castle Project - http://www.castleproject.org/
// Licensed under the Apache License, Version 2.0.
// Extended-section scenario adapted from IronVelocity's MIT-licensed
// TemplatedForeachTests at commit c0b34e310f91f1129ba7a33d03fe4922dd721910:
// https://github.com/afscrome/IronVelocity/commit/c0b34e310f91f1129ba7a33d03fe4922dd721910

namespace NVelocity.Test
{
	using System;
	using System.Collections;
	using System.IO;
	using App;
	using NUnit.Framework;

	[TestFixture]
	public class LegacyForeachCompatibilityTestCase
	{
		private const String AllSectionsTemplate =
			"#foreach($item in ['A','B','C'])\n" +
			"#beforeall\n" +
			"<<\n" +
			"#before\n" +
			"[\n" +
			"#each\n" +
			"$item\n" +
			"#after\n" +
			"]\n" +
			"#between\n" +
			",\n" +
			"#odd\n" +
			"+\n" +
			"#even\n" +
			"-\n" +
			"#afterall\n" +
			">>\n" +
			"#nodata\n" +
			"Nada\n" +
			"#end\n";

		[Test]
		public void CastleExtendedSectionsRenderExactOutput()
		{
			Assert.AreEqual(
				"<<\n[\n+\nA\n]\n,\n[\n-\nB\n]\n,\n[\n+\nC\n]\n>>\n",
				Evaluate(AllSectionsTemplate, new VelocityContext()));
		}

		[Test]
		public void CastleNoDataSectionRendersExactOutput()
		{
			Assert.AreEqual(
				"Nada\n",
				Evaluate(AllSectionsTemplate.Replace("['A','B','C']", "[]"), new VelocityContext()));
		}

		[Test]
		public void StandaloneEnumeratorRemainsAValidForeachSource()
		{
			ArrayList values = new ArrayList { "A", "B", "C" };
			VelocityContext context = new VelocityContext();
			context.Put("values", values.GetEnumerator());

			Assert.AreEqual("ABC", Evaluate("#foreach($value in $values)$value#end", context));
		}

		[Test]
		public void LegacyForeachMetadataReferenceRemainsUnresolved()
		{
			Assert.AreEqual(
				"$foreach.hasNext|$foreach.hasNext|",
				Evaluate("#foreach($item in [1..2])$foreach.hasNext|#end", new VelocityContext()));
		}

		private static String Evaluate(String template, VelocityContext context)
		{
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			StringWriter writer = new StringWriter();
			Assert.IsTrue(engine.Evaluate(context, writer, "legacy-foreach", template));
			return writer.ToString();
		}
	}
}
