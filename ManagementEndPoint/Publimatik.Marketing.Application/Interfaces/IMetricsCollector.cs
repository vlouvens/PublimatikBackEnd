namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface pour la collecte de métriques de performance
/// </summary>
public interface IMetricsCollector
{
    /// <summary>
    /// Incrémente un comptUS avec des labels
    /// </summary>
    void IncrementCounter(string name, string[] labels, double value = 1);

    /// <summary>
    /// Enregistre une valUS dans un histogramme
    /// </summary>
    void RecordHistogram(string name, double value, string[] labels);

    /// <summary>
    /// Définit la valUS d'une jauge
    /// </summary>
    void SetGauge(string name, double value, string[] labels);

    /// <summary>
    /// Observe une durée (pour les histogrammes de timing)
    /// </summary>
    void ObserveDuration(string name, TimeSpan duration, string[] labels);

    /// <summary>
    /// Crée un timer pour mesurer automatiquement la durée
    /// </summary>
    IDisposable StartTimer(string name, string[] labels);
}