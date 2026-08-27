// Copyright 2004-2010 Castle Project - http://www.castleproject.org/
// Licensed under the Apache License, Version 2.0.

namespace NVelocity.Test
{
	using System;
	using System.IO;
	using App;
	using NUnit.Framework;

	[TestFixture]
	public class LegacyMethodInvocationTestCase
	{
		[Test]
		public void MissingReferenceBecomesDefaultDateTimeForDateTimeParameter()
		{
			Assert.AreEqual("default-date", Evaluate("$probe.Date($missing)"));
		}

		[Test]
		public void MissingReferenceBecomesZeroForDecimalParameter()
		{
			Assert.AreEqual("default-decimal", Evaluate("$probe.Decimal($missing)"));
		}

		[Test]
		public void MissingReferenceRemainsNullForNullableParameter()
		{
			Assert.AreEqual("null-date", Evaluate("$probe.NullableDate($missing)"));
		}

		[Test]
		public void MissingReferenceDoesNotSelectPrimitiveParameterMethod()
		{
			Assert.AreEqual("$probe.Integer($missing)", Evaluate("$probe.Integer($missing)"));
		}

		private static String Evaluate(String template)
		{
			VelocityContext context = new VelocityContext();
			context.Put("probe", new ValueTypeProbe());
			VelocityEngine engine = new VelocityEngine();
			engine.Init();
			StringWriter writer = new StringWriter();
			Assert.IsTrue(engine.Evaluate(context, writer, "legacy-method-invocation", template));
			return writer.ToString();
		}

		private sealed class ValueTypeProbe
		{
			public String Date(DateTime value)
			{
				return value == default(DateTime) ? "default-date" : "date";
			}

			public String Decimal(Decimal value)
			{
				return value == System.Decimal.Zero ? "default-decimal" : "decimal";
			}

			public String NullableDate(DateTime? value)
			{
				return value.HasValue ? "date" : "null-date";
			}

			public String Integer(Int32 value)
			{
				return "integer-" + value;
			}
		}
	}
}
