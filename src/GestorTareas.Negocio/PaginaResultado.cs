namespace GestorTareas.Negocio;

public sealed record PaginaResultado<T>(
    int Pagina,
    int Tamano,
    int Total,
    IReadOnlyList<T> Elementos);
