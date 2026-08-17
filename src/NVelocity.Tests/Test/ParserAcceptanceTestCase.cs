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
