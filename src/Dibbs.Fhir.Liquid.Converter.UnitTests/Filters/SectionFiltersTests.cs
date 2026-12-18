// -------------------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dibbs.Fhir.Liquid.Converter.DataParsers;
using Fluid;
using Fluid.Values;
using Xunit;

namespace Dibbs.Fhir.Liquid.Converter.UnitTests.FilterTests
{
    public class SectionFiltersTests
    {
        private static readonly Dictionary<string, object> TestData = LoadTestData();

        [Fact]
        public async Task GetFirstCcdaSectionsByTemplateIdTests()
        {
            const string templateIdContent = "2.16.840.1.113883.10.20.22.2.10";
            var context = new TemplateContext();

            var input = FluidValue.Create(TestData, context.Options);
            var emptyInput = ObjectValue.Create(new object());
            var arguments = new FilterArguments(StringValue.Create(templateIdContent));

            var noData = await Filters.GetFirstCcdaSectionsByTemplateId(emptyInput, arguments, context);
            Assert.Equal(0, await Assert.IsType<DictionaryValue>(noData).EnumerateAsync(context).CountAsync());

            var noId = await Filters.GetFirstCcdaSectionsByTemplateId(input, new FilterArguments(StringValue.Empty), context);
            Assert.Equal(0, await Assert.IsType<DictionaryValue>(noId).EnumerateAsync(context).CountAsync());

            var sections = await Filters.GetFirstCcdaSectionsByTemplateId(input, arguments, context);
            Assert.Equal(1, await Assert.IsType<DictionaryValue>(sections).EnumerateAsync(context).CountAsync());
            var section = await sections.GetValueAsync("2_16_840_1_113883_10_20_22_2_10", context);
            Assert.Equal(6, await Assert.IsType<DictionaryValue>(section).EnumerateAsync(context).CountAsync());

            await Assert.ThrowsAsync<NullReferenceException>(async () => await Filters.GetFirstCcdaSectionsByTemplateId(NilValue.Instance, arguments, context));
            await Assert.ThrowsAsync<NullReferenceException>(async () => await Filters.GetFirstCcdaSectionsByTemplateId(emptyInput, FilterArguments.Empty, context));
        }

        private static Dictionary<string, object> LoadTestData()
        {
            var dataContent = File.ReadAllText(Path.Join(TestConstants.SampleDataDirectory, "eCR", "yoda_eICR.xml"));
            var parser = new CcdaDataParser();
            return parser.Parse(dataContent) as Dictionary<string, object>;
        }
    }
}
