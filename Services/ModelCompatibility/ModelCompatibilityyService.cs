
using LocalAIHub.Services.ModelCompatibility.Adapters;

namespace LocalAIHub.Services.ModelCompatibility;

public class ModelCompatibilityService
{
    private readonly NativeToolCallingAdapter _nativeAdapter;
    private readonly PromptBasedToolAdapter _promptAdapter;

    public ModelCompatibilityService()
    {
        _nativeAdapter = new NativeToolCallingAdapter();
        _promptAdapter = new PromptBasedToolAdapter();
    }

    /// <summary>
    /// Selecciona el adaptador según las capacidades
    /// conocidas del modelo.
    /// </summary>
    public IModelToolAdapter GetAdapter(bool supportsNativeToolCalling)
    {
        return supportsNativeToolCalling
            ? _nativeAdapter
            : _promptAdapter;
    }
}
