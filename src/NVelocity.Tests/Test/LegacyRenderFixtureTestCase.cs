// Copyright 2004-2010 Castle Project - http://www.castleproject.org/
// Licensed under the Apache License, Version 2.0.

namespace NVelocity.Test
{
	using System;
	using System.IO;
	using System.Text;
	using App;
	using global::Commons.Collections;
	using NUnit.Framework;
	using Runtime;

	[TestFixture]
	public class LegacyRenderFixtureTestCase
	{
		[TestCase("if")]
		[TestCase("ifstatement")]
		public void ExistingTemplateOutputMatchesGoldenFileByteForByte(String fixtureName)
		{
			ExtendedProperties properties = new ExtendedProperties();
			properties.SetProperty(RuntimeConstants.FILE_RESOURCE_LOADER_PATH, TemplateTest.FILE_RESOURCE_LOADER_PATH);
			VelocityEngine engine = new VelocityEngine();
			engine.Init(properties);

			Template template = engine.GetTemplate(fixtureName + ".vm");
			StringWriter writer = new StringWriter();
			template.Merge(new VelocityContext(), writer);

			String expectedPath = Path.Combine(TemplateTest.COMPARE_DIR, fixtureName + ".cmp");
			CollectionAssert.AreEqual(File.ReadAllBytes(expectedPath), Encoding.UTF8.GetBytes(writer.ToString()));
		}

		[Test]
		public void InlineWhitespaceSensitiveFixtureRendersExactly()
		{
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			StringWriter writer = new StringWriter();

			engine.Evaluate(
				new VelocityContext(),
				writer,
				"whitespace-golden",
				"header\n#if(true)  kept  \n#else  removed  \n#end\nfooter\n");

			Assert.AreEqual("header\n  kept  \nfooter\n", writer.ToString());
		}

		[TestCase(true, "castle-monorail-confirm-true.cmp")]
		[TestCase(false, "castle-monorail-confirm-false.cmp")]
		public void PublicCastleMonoRailTemplateFragmentMatchesGoldenFile(Boolean useModelName, String expectedFile)
		{
			ExtendedProperties properties = new ExtendedProperties();
			properties.SetProperty(RuntimeConstants.FILE_RESOURCE_LOADER_PATH, TemplateTest.FILE_RESOURCE_LOADER_PATH);
			VelocityEngine engine = new VelocityEngine();
			engine.Init(properties);

			VelocityContext context = new VelocityContext();
			context.Put("useModelName", useModelName);
			StringWriter writer = new StringWriter();
			engine.GetTemplate("downstream/castle-monorail-confirm.vm").Merge(context, writer);

			String expectedPath = Path.Combine(TemplateTest.FILE_RESOURCE_LOADER_PATH, "downstream", expectedFile);
			CollectionAssert.AreEqual(File.ReadAllBytes(expectedPath), Encoding.UTF8.GetBytes(writer.ToString()));
		}
	}
}
