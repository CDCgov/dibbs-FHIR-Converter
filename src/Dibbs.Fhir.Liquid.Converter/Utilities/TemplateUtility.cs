// -------------------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using Dibbs.Fhir.Liquid.Converter.Exceptions;
using Dibbs.Fhir.Liquid.Converter.Models;
using Dibbs.Fhir.Liquid.Converter.Tags;
using Fluid;
using Fluid.Ast;
using Microsoft.Extensions.FileProviders;

namespace Dibbs.Fhir.Liquid.Converter.Utilities
{
    public static class TemplateUtility
    {
        private static readonly string TemplateDirectoryValue = Environment.GetEnvironmentVariable("TEMPLATES_PATH") ?? "../../data/Templates/eCR";

        // Instantiating a FluidParser instance is expensive
        // so this is the one we will use across the whole application
        public static readonly FluidParser Parser;

        static TemplateUtility()
        {
            Parser = new FluidParser(new FluidParserOptions
            {
                AllowParentheses = true,

                // Existing templates use escaped backslashes in regular expressions.
                AllowStringEscapeSequences = true,
            });
            Parser.RegisteredTags["include"] = Parser.RegisteredTags["include"]
                .Then<Statement>(static statement => new CompatibilityIncludeStatement((IncludeStatement)statement));
            Parser.RegisterParserTag(
                "evaluate",
                EvaluateParser.Parser,
                static (statement, output, encoder, context) => statement.WriteToAsync(output, encoder, context));
        }

        public static string RootTemplateParentPathScope => "RootTemplateParentPath";

        public static string RootTemplate => "EICR";

        public static string TemplateDirectory => TemplateDirectoryValue;

        public static JavaScriptEncoder JsonStringEncoder => JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

        public static TemplateOptions CreateTemplateOptions(IFileProvider fileProvider)
        {
            var builder = new TemplateOptionsBuilder()
                .WithMaxSteps(10_000_000)
                .WithFileProvider(new FileProviderTemplateFileProvider(fileProvider));

            AddFilters(builder);
            return builder.Build();
        }

        public static void AddFilters(TemplateOptionsBuilder options)
        {
            // CollectionFilters
            options.AddFilter("to_array", Filters.ToArray);
            options.AddFilter("batch_render", Filters.BatchRender);
            options.AddFilter("nested_where", Filters.NestedWhere);

            // CustomFilters
            options.AddFilter("clean_string_from_tabs", Filters.CleanStringFromTabs);
            options.AddFilter("print_object", Filters.PrintObject);
            options.AddFilter("get_loinc_name", Filters.GetLoincName);
            options.AddFilter("get_snomed_name", Filters.GetSnomedName);
            options.AddFilter("get_rxnorm_name", Filters.GetRxnormName);
            options.AddFilter("find_inner_text_by_id", Filters.FindInnerTextById);
            options.AddFilter("format_quantity", Filters.FormatQuantity);

            // DateFilters
            options.AddFilter("add_hyphens_date", Filters.AddHyphensDate);
            options.AddFilter("format_as_date_time", Filters.FormatAsDateTime);
            options.AddFilter("now", Filters.Now);
            options.AddFilter("format_width_as_period", Filters.FormatWidthAsPeriod);

            // GeneralFilters
            options.AddFilter("prepend_id", Filters.PrependID);
            options.AddFilter("generate_uuid", Filters.GenerateUUID);
            options.AddFilter("get_property", Filters.GetProperty);
            options.AddFilter("remove_prefix", Filters.RemovePrefix);

            // SectionFilters
            options.AddFilter("get_first_ccda_sections_by_template_id", Filters.GetFirstCcdaSectionsByTemplateId);

            // StringFilters
            options.AddFilter("remove_regex", Filters.RemoveRegex);
            options.AddFilter("match", Filters.Match);
            options.AddFilter("to_xhtml", Filters.ToXhtml);
            options.AddFilter("prepend", Filters.Prepend);
            options.AddFilter("append", Filters.Append);
            options.AddFilter("to_json_string", Filters.ToJsonString);
            options.AddFilter("gzip", Filters.Gzip);
            options.AddFilter("format_valuequantity", Filters.FormatValueQuantity);
            options.AddFilter("extract_unit", Filters.ExtractUnit);
        }

        public static IFluidTemplate ParseTemplate(string templateKey, string content)
        {
            if (IsCodeMappingTemplate(templateKey))
            {
                return ParseCodeMapping(content);
            }
            else
            {
                return ParseLiquidTemplate(templateKey, content);
            }
        }

        public static IFluidTemplate ParseCodeMapping(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            try
            {
                var mapping = JsonSerializer.Deserialize<CodeMapping>(content);
                if (mapping?.Mapping == null)
                {
                    throw new TemplateLoadException(FhirConverterErrorCode.InvalidCodeMapping, Resources.InvalidCodeMapping);
                }
            }
            catch (JsonException ex)
            {
                throw new TemplateLoadException(FhirConverterErrorCode.InvalidCodeMapping, Resources.InvalidCodeMapping, ex);
            }

            // Provide an empty template since the data is in the model
            if (!Parser.TryParse(string.Empty, out var template, out var error))
            {
                throw new TemplateLoadException(
                    FhirConverterErrorCode.TemplateSyntaxError,
                    $"Failed to parse code mapping template: {error}");
            }

            return template;
        }

        public static IFluidTemplate ParseLiquidTemplate(string templateName, string content)
        {
            if (content == null)
            {
                return null;
            }

            try
            {
                if (Parser.TryParse(content, out var template, out var error))
                {
                    return template;
                }
                else
                {
                    throw new TemplateLoadException(
                        FhirConverterErrorCode.TemplateSyntaxError,
                        string.Format(Resources.TemplateSyntaxError, templateName, error));
                }
            }
            catch (Exception ex)
            {
                throw new TemplateLoadException(FhirConverterErrorCode.TemplateSyntaxError, string.Format(Resources.TemplateSyntaxError, templateName, ex.Message), ex);
            }
        }

        public static bool IsCodeMappingTemplate(string templateKey)
        {
            return templateKey.EndsWith("ValueSet/ValueSet", StringComparison.InvariantCultureIgnoreCase);
        }

        public static string GetRootTemplateParentPath(string rootTemplate)
        {
            string[] rootTemplateParts = rootTemplate.Split('/');
            return string.Join("/", rootTemplateParts, 0, rootTemplateParts.Length - 1);
        }

        public static string GetFormattedTemplatePath(string templateName, string rootTemplateParentPath = "")
        {
            return string.IsNullOrEmpty(rootTemplateParentPath) ? templateName : string.Format("{0}/{1}", rootTemplateParentPath, templateName);
        }
    }
}