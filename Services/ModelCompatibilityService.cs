
using System.Text.RegularExpressions;
using LocalAIHub.Models;

namespace LocalAIHub.Services;

public class ModelCompatibilityService
{
    private readonly HardwareDetectionService _hardwareService;
    private readonly GpuMonitoringService _gpuService;

    private const double GiB = 1024d * 1024d * 1024d;

    public ModelCompatibilityService(
        HardwareDetectionService hardwareService,
        GpuMonitoringService gpuService)
    {
        _hardwareService = hardwareService;
        _gpuService = gpuService;
    }

    
public async Task<HardwareMemorySnapshot> GetHardwareSnapshotAsync(
    CancellationToken cancellationToken = default)
{
    var memory = await Task.Run(
        () => _hardwareService.GetMemoryInfo(),
        cancellationToken
    );

    cancellationToken.ThrowIfCancellationRequested();

    var readings = await Task.Run(
        () => _gpuService.GetGpuSensors(),
        cancellationToken
    );

    return new HardwareMemorySnapshot
    {
        AvailableRamGB = memory.AvailableBytes / GiB,

        AvailableVramGB = GetGpuMemoryGB(
            readings,
            "GPU Memory Free",
            "D3D Dedicated Memory Free"
        )
    };
}

public Task<ModelRecommendation> EvaluateAsync(
    ModelSuggestion model,
    CancellationToken cancellationToken = default)
{
    return EvaluateAsync(
        model,
        null,
        cancellationToken
    );
}

public Task<ModelRecommendation> EvaluateAsync(
    ModelSuggestion model,
    HardwareMemorySnapshot? snapshot,
    CancellationToken cancellationToken = default)
{
    cancellationToken.ThrowIfCancellationRequested();

    var recommendation = new ModelRecommendation
    {
        Name = model.Name,
        DisplayName = model.Name,
        Description = model.Description,
        RecommendedQuantization = "Q4 estimada"
    };

    double? parameters = GetParameterCount(model);

    if (!parameters.HasValue)
    {
        return Task.FromResult(SetResult(
            recommendation,
            "Sin evaluar",
            "No se pudo determinar la cantidad de parámetros del modelo.",
            "No disponible"
        ));
    }

    if (snapshot == null)
    {
        return EvaluateWithSnapshotAsync(
            model,
            recommendation,
            parameters.Value,
            cancellationToken
        );
    }

    return Task.FromResult(
        EvaluateUsingSnapshot(
            recommendation,
            parameters.Value,
            snapshot
        )
    );
}

private async Task<ModelRecommendation> EvaluateWithSnapshotAsync(
    ModelSuggestion model,
    ModelRecommendation recommendation,
    double parameters,
    CancellationToken cancellationToken)
{
    var snapshot = await GetHardwareSnapshotAsync(cancellationToken);

    return EvaluateUsingSnapshot(
        recommendation,
        parameters,
        snapshot
    );
}

private static ModelRecommendation EvaluateUsingSnapshot(
    ModelRecommendation recommendation,
    double parameters,
    HardwareMemorySnapshot snapshot)
{
    double availableRamGB = snapshot.AvailableRamGB;
    double? availableVramGB = snapshot.AvailableVramGB;

    double modelWeightsGB = parameters * 0.65;

    double requiredRamGB = modelWeightsGB + 3.0;
    double requiredVramGB = modelWeightsGB + 2.0;

    recommendation.EstimatedRamBytes =
        (long)(requiredRamGB * GiB);

    recommendation.EstimatedVramBytes =
        (long)(requiredVramGB * GiB);

    recommendation.RecommendedQuantization = "Q4 estimada";

    double usableRamGB = Math.Max(
        0,
        availableRamGB - 4.0
    );

    if (availableVramGB.HasValue &&
        availableVramGB.Value >= requiredVramGB * 1.20)
    {
        return SetResult(
            recommendation,
            "Recomendado",
            $"La VRAM disponible ofrece un buen margen. " +
            $"Necesidad estimada: {requiredVramGB:0.0} GB.",
            "Adecuado para ejecución principalmente en GPU."
        );
    }

    if (availableVramGB.HasValue &&
        availableVramGB.Value >= requiredVramGB)
    {
        return SetResult(
            recommendation,
            "Apto",
            $"La VRAM alcanza, aunque con poco margen. " +
            $"Necesidad estimada: {requiredVramGB:0.0} GB.",
            "Podría funcionar en GPU con un contexto moderado."
        );
    }

    if (usableRamGB >= requiredRamGB)
    {
        return SetResult(
            recommendation,
            "Apto",
            $"La RAM podría permitir la ejecución sin GPU. " +
            $"Necesidad estimada: {requiredRamGB:0.0} GB.",
            "Funcionaría principalmente con CPU y podría ser más lento."
        );
    }

    double usableVramGB = availableVramGB.HasValue
        ? Math.Max(0, availableVramGB.Value - 1.0)
        : 0;

    if (availableVramGB.HasValue &&
        usableVramGB >= 1.5 &&
        usableVramGB + usableRamGB >= requiredRamGB)
    {
        return SetResult(
            recommendation,
            "Apto",
            "La combinación de VRAM y RAM podría permitir una ejecución híbrida. " +
            "La distribución real dependerá de Ollama.",
            "Parte del modelo podría ejecutarse en GPU y otra parte en CPU."
        );
    }

    return SetResult(
        recommendation,
        "No recomendado",
        $"RAM estimada: {requiredRamGB:0.0} GB. " +
        $"RAM disponible: {availableRamGB:0.0} GB. " +
        $"VRAM estimada: {requiredVramGB:0.0} GB. " +
        $"VRAM disponible: " +
        $"{(availableVramGB.HasValue ? $"{availableVramGB.Value:0.0} GB" : "desconocida")}.",
        "Los recursos disponibles podrían ser insuficientes."
    );
}


    private static double? GetParameterCount(ModelSuggestion model)
    {
        string text = $"{model.Name} {model.Parameters}";

        var match = Regex.Match(
            text,
            @"(?<![a-zA-Z0-9])(?<value>\d+(?:[.,]\d+)?)\s*b\b",
            RegexOptions.IgnoreCase
        );

        if (!match.Success)
            return null;

        string value = match.Groups["value"].Value.Replace(',', '.');

        return double.TryParse(
            value,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out double result
        )
            ? result
            : null;
    }

    private static double? GetGpuMemoryGB(
        IReadOnlyList<GpuSensorReading> readings,
        string preferredName,
        string fallbackName)
    {
        var gpuGroups = readings
            .GroupBy(
                sensor => sensor.GpuName,
                StringComparer.OrdinalIgnoreCase
            );

        double totalGB = 0;
        bool found = false;

        foreach (var group in gpuGroups)
        {
            var sensor = group.FirstOrDefault(item =>
                item.SensorName.Equals(
                    preferredName,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            sensor ??= group.FirstOrDefault(item =>
                item.SensorName.Equals(
                    fallbackName,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (sensor?.Value is float value)
            {
                // LibreHardwareMonitor informa estos sensores en MB.
                totalGB += value / 1024d;
                found = true;
            }
        }

        return found ? totalGB : null;
    }

    private static ModelRecommendation SetResult(
        ModelRecommendation recommendation,
        string compatibility,
        string reason,
        string performance)
    {
        recommendation.Compatibility = compatibility;
        recommendation.CompatibilityReason = reason;
        recommendation.PerformanceEstimate = performance;

        recommendation.IsRecommended =
            compatibility == "Recomendado";

        return recommendation;
    }
}
