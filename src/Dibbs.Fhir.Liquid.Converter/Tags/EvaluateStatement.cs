using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Dibbs.Fhir.Liquid.Converter.Exceptions;
using Dibbs.Fhir.Liquid.Converter.FileSystems;
using Dibbs.Fhir.Liquid.Converter.Models;
using Dibbs.Fhir.Liquid.Converter.Utilities;
using Fluid;
using Fluid.Ast;
using Fluid.Values;

namespace Dibbs.Fhir.Liquid.Converter.Tags
{
    public class EvaluateStatement : Statement
    {
        private readonly string _target;
        private readonly string _templateName;
        private readonly Dictionary<string, Expression> _attributes;

        public EvaluateStatement(
            string target,
            string templateName,
            Dictionary<string, Expression> attributes)
        {
            _target = target;
            _templateName = templateName;
            _attributes = attributes;
        }

        public override async ValueTask<Completion> WriteToAsync(
            IFluidOutput output,
            TextEncoder encoder,
            TemplateContext context)
        {
            var templateFileSystem = context.GetValue("file_system").ToObjectValue(context) as IFhirConverterTemplateFileSystem;
            var template = templateFileSystem?.GetTemplate(_templateName, context.GetValue(TemplateUtility.RootTemplateParentPathScope).ToStringValue(context));

            if (template == null)
            {
                throw new RenderException(FhirConverterErrorCode.TemplateNotFound, string.Format(Resources.TemplateNotFound, _templateName));
            }

            foreach (var attr in _attributes)
            {
                var value = await attr.Value.EvaluateAsync(context);
                context.SetValue(attr.Key, value);
            }

            var content = (await template.RenderAsync(context, encoder, isolateContext: false)).Trim();
            context.SetValue(_target, content.Length == 0 ? NilValue.Instance : StringValue.Create(content, encode: false));

            return Completion.Normal;
        }
    }
}