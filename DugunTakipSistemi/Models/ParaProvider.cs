using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Globalization;
namespace DugunTakipSistemi.Models;

public class ParaProvider : IModelBinderProvider, IModelBinder
{
    public IModelBinder? GetBinder(ModelBinderProviderContext c) => c.Metadata.ModelType == typeof(decimal) || c.Metadata.ModelType == typeof(decimal?) ? this : null;
    public Task BindModelAsync(ModelBindingContext ctx)
    {
        var value = ctx.ValueProvider.GetValue(ctx.ModelName);
        if (value == ValueProviderResult.None) return Task.CompletedTask;
        ctx.ModelState.SetModelValue(ctx.ModelName, value);
        if (decimal.TryParse(value.FirstValue?.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var d) && decimal.Round(d, 2) == d)
            ctx.Result = ModelBindingResult.Success(d);
        else ctx.ModelState.TryAddModelError(ctx.ModelName, "En fazla iki ondalık basamak girin.");
        return Task.CompletedTask;
    }
}
