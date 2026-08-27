// Copyright 2004-2010 Castle Project - http://www.castleproject.org/
// Licensed under the Apache License, Version 2.0.

namespace NVelocity.Test
{
	using System;
	using System.IO;
	using App;
	using Exception;
	using NUnit.Framework;

	[TestFixture]
	public class ParserAcceptanceTestCase
	{
		[Test]
		public void ParsesValidNestedConditionalAndTokenBoundaries()
		{
			Assert.AreEqual("before yes after", Evaluate("before #if(true)#if(!false)yes#end#end after"));
		}

		[Test]
		public void PreservesEscapedDirectiveAsLiteralText()
		{
			Assert.AreEqual("#if(true)literal #end", Evaluate("\\#if(true)literal \\#end"));
		}

		[Test]
		public void RejectsUnclosedConditionalWithLocationDiagnostic()
		{
			ParseErrorException exception = Assert.Throws<ParseErrorException>(() => Evaluate("line one\n#if(true)missing end"));

			StringAssert.Contains("line 2", exception.Message.ToLowerInvariant());
			StringAssert.Contains("column", exception.Message.ToLowerInvariant());
		}

		[Test]
		public void RejectsMissingClosingParenthesis()
		{
			Assert.Throws<ParseErrorException>(() => Evaluate("#if(true broken#end"));
		}

		[TestCase("#if(true and false)bad#else good#end", "and")]
		[TestCase("#if(false or true)good#else bad#end", "or")]
		[TestCase("#if(not false)good#else bad#end", "not")]
		[TestCase("#if(1 eq 1)good#else bad#end", "eq")]
		[TestCase("#if(1 ne 2)good#else bad#end", "ne")]
		[TestCase("#if(2 gt 1)good#else bad#end", "gt")]
		[TestCase("#if(2 ge 2)good#else bad#end", "ge")]
		[TestCase("#if(1 lt 2)good#else bad#end", "lt")]
		[TestCase("#if(2 le 2)good#else bad#end", "le")]
		public void LegacyParserRejectsUnsupportedWordFormOperator(String template, String operatorText)
		{
			ParseErrorException exception = Assert.Throws<ParseErrorException>(() => Evaluate(template));

			StringAssert.Contains(operatorText, exception.Message);
		}

		[Test]
		public void WordFormOperatorNamesRemainLiteralOutsideExpressions()
		{
			Assert.AreEqual("and or not eq ne gt ge lt le", Evaluate("and or not eq ne gt ge lt le"));
		}

		[Test]
		public void LegacyParserTreatsBracedElseAsLiteralText()
		{
			Assert.AreEqual(
				"chosen#{else}other",
				Evaluate("#if(true)chosen#{else}other#end"));
		}

		[Test]
		public void LegacyParserDoesNotAcceptUnparsedBlockSyntax()
		{
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			StringWriter writer = new StringWriter();

			Assert.IsFalse(engine.Evaluate(
				new VelocityContext(),
				writer,
				"parser-unparsed-block",
				"#[[raw $name #if(true)yes#end]]#"));
			Assert.AreEqual(String.Empty, writer.ToString());
		}

		private static String Evaluate(String template)
		{
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			StringWriter writer = new StringWriter();
			engine.Evaluate(new VelocityContext(), writer, "parser-acceptance", template);
			return writer.ToString();
		}
	}
}
