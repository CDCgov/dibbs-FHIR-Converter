// -------------------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Fluid;
using Fluid.Values;
using Hl7.Fhir.Model;
using Hl7.Fhir.Rest;
using Hl7.Fhir.Serialization;
using Hl7.Fhir.Specification;
using Hl7.Fhir.Specification.Source;
using Hl7.Fhir.Specification.Terminology;
using Hl7.Fhir.Support;
using Hl7.Fhir.Utility;
using Hl7.Fhir.Validation;
using Xunit;

namespace Dibbs.Fhir.Liquid.Converter.UnitTests.FilterTests
{
    public class StringFiltersTests
    {
        [Fact]
        public void MatchTest()
        {
            var context = new TemplateContext();
            Assert.Empty(Filters.Match(StringValue.Create(string.Empty), new FilterArguments(StringValue.Create("[0-9]")), context).Result.ToStringValue(context));
            Assert.Empty(Filters.Match(NilValue.Instance, new FilterArguments(StringValue.Create("[0-9]")), context).Result.ToStringValue(context));
            Assert.Single(Filters.Match(StringValue.Create("foo1"), new FilterArguments(StringValue.Create("[0-9]")), context).Result.ToStringValue(context));

            Assert.Throws<ArgumentNullException>(() => Filters.Match(StringValue.Create("foo1"), new FilterArguments(NilValue.Instance), context).Result.ToStringValue(context));
            Assert.ThrowsAny<ArgumentException>(() => Filters.Match(StringValue.Create("foo1"), new FilterArguments(StringValue.Create("[a-z")), context).Result.ToStringValue(context));
        }

        [Fact]
        public void ToJsonStringTests()
        {
            var context = new TemplateContext();
            Assert.Equal(Filters.ToJsonString(NilValue.Instance, FilterArguments.Empty, context).Result, NilValue.Instance);
            Assert.Equal(
                @"[""a"",""b""]",
                Filters.ToJsonString(FluidValue.Create(new List<string>() { "a", "b" }, context.Options), FilterArguments.Empty, context).Result.ToStringValue(context));
        }

        [Fact]
        public void GzipTest()
        {
            var context = new TemplateContext();

            // Gzip function is operation system related.
            var actual = Filters.Gzip(StringValue.Create("uncompressed"), FilterArguments.Empty, context);
            var expected = new List<string>
            {
                "H4sIAAAAAAAACivNS87PLShKLS5OTQEA3a5CsQwAAAA=",
                "H4sIAAAAAAAAEyvNS87PLShKLS5OTQEA3a5CsQwAAAA=",
                "H4sIAAAAAAAAAyvNS87PLShKLS5OTQEA3a5CsQwAAAA=",
            };
            Assert.Contains(actual.Result.ToStringValue(context), expected);
            Assert.Equal(string.Empty, Filters.Gzip(StringValue.Create(string.Empty), FilterArguments.Empty, context).Result.ToStringValue(context));

            Assert.Equal(NilValue.Instance, Filters.Gzip(NilValue.Instance, FilterArguments.Empty, context));
        }

        public class ToXHtml
        {
            [Fact]
            public void Basic()
            {
                var testString = "<div xmlns=\"http://www.w3.org/1999/xhtml\">Content</div>";
                var context = new TemplateContext();
                var result = Filters.ToXhtml(StringValue.Create(testString), FilterArguments.Empty, context).Result.ToStringValue(context);

                Assert.Equal(testString, result);
            }

            [Fact]
            public void MultipleRoot()
            {
                var testString = "<table>Content</table><div>More stuff</div>";
                var expected = $"<div xmlns=\"http://www.w3.org/1999/xhtml\">{testString}</div>";
                var context = new TemplateContext();
                var result = Filters.ToXhtml(StringValue.Create(testString), FilterArguments.Empty, context).Result.ToStringValue(context);

                Assert.Equal(expected, result);
            }

            [Fact]
            public void NestedBadTag()
            {
                var testString = "<div xmlns=\"http://www.w3.org/1999/xhtml\"><paragraph>Content</paragraph></div>";
                var expected = "<div xmlns=\"http://www.w3.org/1999/xhtml\"><p>Content</p></div>";
                var context = new TemplateContext();
                var result = Filters.ToXhtml(StringValue.Create(testString), FilterArguments.Empty, context).Result.ToStringValue(context);

                Assert.Equal(expected, result);
            }

            [Fact]
            public void TopLevelBadTag()
            {
                var testString = "<paragraph>Content</paragraph>";
                var expected = "<div xmlns=\"http://www.w3.org/1999/xhtml\"><p>Content</p></div>";
                var context = new TemplateContext();
                var result = Filters.ToXhtml(StringValue.Create(testString), FilterArguments.Empty, context).Result.ToStringValue(context);

                Assert.Equal(expected, result);
            }

            [Fact]
            public void BadNamespace()
            {
                var testString = "<p xmlns=\"urn:hl7-org:v3\">Content</p>";
                var expected = "<div xmlns=\"http://www.w3.org/1999/xhtml\"><p>Content</p></div>";
                var context = new TemplateContext();
                var result = Filters.ToXhtml(StringValue.Create(testString), FilterArguments.Empty, context).Result.ToStringValue(context);

                Assert.Equal(expected, result);
            }

            [Fact]
            public void IdAttribute()
            {
                var testString = "<p ID=\"1234\">Content</p>";
                var expected = $"<div xmlns=\"http://www.w3.org/1999/xhtml\"><p id=\"1234\">Content</p></div>";
                var context = new TemplateContext();
                var result = Filters.ToXhtml(StringValue.Create(testString), FilterArguments.Empty, context).Result.ToStringValue(context);

                Assert.Equal(expected, result);
            }

            [Fact]
            public void BadAttribute()
            {
                var testString = "<p TEST=\"test\">Content</p>";
                var expected = $"<div xmlns=\"http://www.w3.org/1999/xhtml\"><p>Content</p></div>";
                var context = new TemplateContext();
                var result = Filters.ToXhtml(StringValue.Create(testString), FilterArguments.Empty, context).Result.ToStringValue(context);

                Assert.Equal(expected, result);
            }
        }
    }
}
