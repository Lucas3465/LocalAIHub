
namespace LocalAIHub.Models.Search;

/// <summary>
/// Representa la decisión tomada por el coordinador
/// sobre el uso de recursos locales e Internet.
/// </summary>
public class SearchDecision
{
    public bool RequiresSecurityVerification { get; set; }
    /// <summary>
    /// Indica si se autoriza ejecutar búsquedas externas.
    /// </summary>
    public bool AllowWebSearch { get; set; }

    /// <summary>
    /// Indica si se debe intentar resolver la solicitud
    /// utilizando recursos locales.
    /// </summary>
    public bool UseLocalResources { get; set; } = true;

    /// <summary>
    /// Indica si la solicitud puede continuar sin Internet.
    /// </summary>
    public bool CanProceedOffline { get; set; } = true;

    /// <summary>
    /// Indica si se requiere información externa actualizada.
    /// </summary>
    public bool RequiresCurrentInformation { get; set; }

    /// <summary>
    /// Motivo principal de la decisión.
    /// </summary>
    public string Reason { get; set; } = "";

    /// <summary>
    /// Restricciones que deben respetarse durante la ejecución.
    /// </summary>
    public List<string> Restrictions { get; set; } = new();

    /// <summary>
    /// Cantidad máxima de consultas externas autorizadas.
    /// </summary>
    public int MaximumSearchQueries { get; set; }

    /// <summary>
    /// Indica si la decisión requiere informar al usuario
    /// sobre limitaciones o falta de información.
    /// </summary>
    public bool RequiresUserNotice { get; set; }

    /// <summary>
    /// Explicación de la limitación que debe comunicarse.
    /// </summary>
    public string? UserNotice { get; set; }
}
