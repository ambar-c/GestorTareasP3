namespace GestorTareas.Negocio;

public static class Paginacion
{
    public const int PorDefecto = 20;
    public const int Maximo = 100;

    public static (bool Valido, int Pagina, int Tamano, string? Error) Validar(
        int? pagina,
        int? tamano)
    {
        int paginaNormalizada = pagina ?? 1;
        int tamanoNormalizado = tamano ?? PorDefecto;

        if (paginaNormalizada < 1)
        {
            return (false, paginaNormalizada, tamanoNormalizado,
                "La página debe ser mayor o igual a 1.");
        }

        if (tamanoNormalizado < 1 || tamanoNormalizado > Maximo)
        {
            return (false, paginaNormalizada, tamanoNormalizado,
                $"El tamaño debe estar entre 1 y {Maximo}.");
        }

        return (true, paginaNormalizada, tamanoNormalizado, null);
    }
}
