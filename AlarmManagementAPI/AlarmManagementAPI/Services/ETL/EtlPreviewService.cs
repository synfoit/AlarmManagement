namespace AlarmManagementAPI.Services.ETL;

using AlarmManagementAPI.Services.Collector;
using global::AlarmManagementAPI.Dtos;

public sealed class EtlPreviewService
{
    private readonly ISourceReader _reader;
    private readonly TransformationRuleEngine _engine;
    private readonly ICollectorConfigurationService _collectorConfig;

    public EtlPreviewService(
        ISourceReader reader,
        TransformationRuleEngine engine,
        ICollectorConfigurationService collectorConfigurationService)
    {
        _reader = reader;
        _engine = engine;
        _collectorConfig = collectorConfigurationService;

    }

    public async Task<PreviewResponse> PreviewAsync(
        EtlConfigurationDto config,
        int sampleSize,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var result = new List<Dictionary<string, object?>>();
        int collectorNo = _collectorConfig.getCollectorNo(config.CollectorId);
        var schema = await _reader.GetSchemaAsync(
            config.CollectorId,
          "Collector_Row_"+ collectorNo,
            cancellationToken);

        var availableColumns = schema
            .Select(c => c.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var mapping in config.Mappings)
        {
            if (!availableColumns.Contains(mapping.SourceColumn))
                errors.Add(
                    $"Source column '{mapping.SourceColumn}' does not exist.");

            if (string.IsNullOrWhiteSpace(mapping.TargetColumn))
                errors.Add("A target column is required.");
        }

        if (errors.Count > 0)
            return new PreviewResponse(0, result, errors);

        var sourceRows = await _reader.ReadAsync(
            config.CollectorId,
            "Collector_Row_" + config.CollectorId,
            Math.Clamp(sampleSize, 1, 100),
            cancellationToken);

        foreach (var sourceRow in sourceRows)
        {
            var outputRow = new Dictionary<string, object?>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var mapping in config.Mappings)
            {
                try
                {
                    var original = sourceRow[mapping.SourceColumn];

                    outputRow[$"Original_{mapping.SourceColumn}"] =
                        original == DBNull.Value ? null : original;

                    outputRow[mapping.TargetColumn] =
                        _engine.Apply(original, mapping.Rules);
                }
                catch (Exception ex)
                {
                    errors.Add(
                        $"Column '{mapping.SourceColumn}': {ex.Message}");
                }
            }

            result.Add(outputRow);
        }

        return new PreviewResponse(
            sourceRows.Count,
            result,
            errors.Distinct().ToList());
    }
}