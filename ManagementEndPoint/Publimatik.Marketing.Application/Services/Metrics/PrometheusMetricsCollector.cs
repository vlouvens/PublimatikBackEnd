using Microsoft.Extensions.Logging;
using Prometheus;
using Publimatik.Marketing.Application.Interfaces;

namespace Publimatik.Marketing.Application.Services.Metrics;

/// <summary>
/// Implémentation du collectUS de métriques utilisant Prometheus
/// </summary>
public class PrometheusMetricsCollector : IMetricsCollector
{
    private readonly ILogger<PrometheusMetricsCollector> _logger;

    public PrometheusMetricsCollector(ILogger<PrometheusMetricsCollector> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Incrémente un compteur Prometheus
    /// </summary>
    /// <param name="name">Nom du comptUS</param>
    /// <param name="labels">Labels pour catégoriser la métrique</param>
    /// <param name="value">ValUS d'incrémentation (défaut: 1)</param>
    public void IncrementCounter(string name, string[] labels, double value = 1)
    {
        try
        {
            var counter = Prometheus.Metrics.CreateCounter(name, name, labels);
            counter.WithLabels(labels).Inc(value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de l'incrémentation du comptUS {MetricName}", name);
        }
    }

    /// <summary>
    /// Enregistre une valUS dans un histogramme Prometheus
    /// </summary>
    /// <param name="name">Nom de l'histogramme</param>
    /// <param name="value">ValUS à enregistrer</param>
    /// <param name="labels">Labels pour catégoriser la métrique</param>
    public void RecordHistogram(string name, double value, string[] labels)
    {
        try
        {
            var histogram = Prometheus.Metrics.CreateHistogram(name, name, new HistogramConfiguration
            {
                LabelNames = labels,
                // Buckets adaptés aux durées de traitement en secondes
                Buckets = new[] { 0.1, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300, 600 }
            });
            histogram.WithLabels(labels).Observe(value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de l'enregistrement dans l'histogramme {MetricName}", name);
        }
    }

    /// <summary>
    /// Définit la valUS d'une jauge Prometheus
    /// </summary>
    /// <param name="name">Nom de la jauge</param>
    /// <param name="value">ValUS à définir</param>
    /// <param name="labels">Labels pour catégoriser la métrique</param>
    public void SetGauge(string name, double value, string[] labels)
    {
        try
        {
            var gauge = Prometheus.Metrics.CreateGauge(name, name, labels);
            gauge.WithLabels(labels).Set(value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la définition de la jauge {MetricName}", name);
        }
    }

    /// <summary>
    /// Observe une durée (pour les histogrammes de timing)
    /// </summary>
    /// <param name="name">Nom de la métrique</param>
    /// <param name="duration">Durée observée</param>
    /// <param name="labels">Labels pour catégoriser la métrique</param>
    public void ObserveDuration(string name, TimeSpan duration, string[] labels)
    {
        RecordHistogram(name, duration.TotalSeconds, labels);
    }

    /// <summary>
    /// Crée un timer pour mesurer automatiquement la durée
    /// </summary>
    /// <param name="name">Nom de la métrique</param>
    /// <param name="labels">Labels pour catégoriser la métrique</param>
    /// <returns>Timer disposable</returns>
    public IDisposable StartTimer(string name, string[] labels)
    {
        return new PrometheusTimer(name, labels, this);
    }

    /// <summary>
    /// Timer Prometheus pour mesurer automatiquement les durées
    /// </summary>
    private class PrometheusTimer : IDisposable
    {
        private readonly string _name;
        private readonly string[] _labels;
        private readonly PrometheusMetricsCollector _collector;
        private readonly DateTime _startTime;

        public PrometheusTimer(string name, string[] labels, PrometheusMetricsCollector collector)
        {
            _name = name;
            _labels = labels;
            _collector = collector;
            _startTime = DateTime.UtcNow;
        }

        public void Dispose()
        {
            var duration = DateTime.UtcNow - _startTime;
            _collector.ObserveDuration(_name, duration, _labels);
        }
    }
}