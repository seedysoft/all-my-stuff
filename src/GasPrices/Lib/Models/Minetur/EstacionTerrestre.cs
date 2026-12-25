using Seedysoft.Libs.Core.Extensions;

namespace Seedysoft.GasPrices.Lib.Models.Minetur;

public readonly record struct Body
{
    public Body() => EstacionesTerrestres = [];

    [J("Fecha")] public string? Fecha { get; init; }
    /// <summary>
    /// Sample: 05/02/2025 20:43:02
    /// </summary>
    public DateTimeOffset DateTimeOffset
    {
        get
        {
            return DateTimeOffset.TryParseExact(
                input: Fecha,
                format: "dd/MM/yyyy HH:mm:ss",
                formatProvider: Libs.Core.Constants.Globalization.DateTimeFormatInfoES,
                styles: System.Globalization.DateTimeStyles.AssumeUniversal,
                result: out DateTimeOffset res)
            ? res
            : DateTimeOffset.MinValue;
        }
    }

    [J("ListaEESSPrecio")] public EstacionTerrestre[] EstacionesTerrestres { get; init; }

    [J("Nota")] public string? Nota { get; init; }

    [J("ResultadoConsulta")] public string? ResultadoConsulta { get; init; }
}

public sealed class EstacionTerrestre
{
    [J("C.P.")] public string? CodigoPostal { get; init; }

    [J("Dirección")] public string? Direccion { get; init; }

    [J("Horario")] public string? Horario { get; init; }

    [J("Localidad")] public string? Localidad { get; init; }

    [J("Latitud")] public required string Latitud { get; init; }
    public double Lat => double.Parse(Latitud, Libs.Core.Constants.Globalization.NumberFormatInfoES);

    [J("Longitud (WGS84)")] public required string Longitud { get; init; }
    public double Lon => double.Parse(Longitud, Libs.Core.Constants.Globalization.NumberFormatInfoES);

    public Libs.Core.Models.Location LatLng => new(Lat, Lon);

    public string? Margen { get; init; }

    public string? Municipio { get; init; }

    //[J("Remisión")] //public string? Remision { get; init; }

    [J("Rótulo")] public string? Rotulo { get; init; }

    //[J("Tipo Venta")] //public string? TipoVenta { get; init; }

    //[J("IDEESS"), K(typeof(Core.Extensions.ParseStringConverter))] //public long IdEstacionServicio { get; init; }

    //[J("IDMunicipio"), K(typeof(Core.Extensions.ParseStringConverter))] //public long IdMunicipio { get; init; }

    [J("IDProvincia")] public string? IdProvincia { get; init; }

    //[J("IDCCAA"), K(typeof(Core.Extensions.ParseStringConverter))] //public long IdComunidad { get; init; }

    public string DireccionParsed => $"{Direccion} - {CodigoPostal} <br> {Localidad} {(string.Equals(Localidad, Municipio, StringComparison.OrdinalIgnoreCase) ? string.Empty : Municipio)}".Trim();

    [J("Precio Adblue")] public string? PrecioAdblue { get; init; }

    //[J("Precio Amoniaco")] public string? PrecioAmoniaco { get; init; }

    [J("Precio Biodiesel")] public string? PrecioBiodiesel { get; init; }

    //[J("Precio Bioetanol")] public string? PrecioBioetanol { get; init; }

    //[J("Precio Biogas Natural Comprimido")] public string? PrecioBiogasNaturalComprimido { get; init; }

    //[J("Precio Biogas Natural Licuado")] public string? PrecioBiogasNaturalLicuado { get; init; }

    [J("Precio Diésel Renovable")] public string? PrecioDieselRenovable { get; init; }

    //[J("Precio Gas Natural Comprimido")] public string? PrecioGasNaturalComprimido { get; init; }

    //[J("Precio Gas Natural Licuado")] public string? PrecioGasNaturalLicuado { get; init; }

    //[J("Precio Gases licuados del petróleo")] public string? PrecioGasesLicuadosDelPetróleo { get; init; }

    [J("Precio Gasoleo A")] public string? PrecioGasoleoA { get; init; }

    [J("Precio Gasoleo B")] public string? PrecioGasoleoB { get; init; }

    [J("Precio Gasoleo Premium")] public string? PrecioGasoleoPremium { get; init; }

    [J("Precio Gasolina 95 E10")] public string? PrecioGasolina95E10 { get; init; }

    [J("Precio Gasolina 95 E25")] public string? PrecioGasolina95E25 { get; init; }

    [J("Precio Gasolina 95 E5")] public string? PrecioGasolina95E5 { get; init; }

    [J("Precio Gasolina 95 E5 Premium")] public string? PrecioGasolina95E5Premium { get; init; }

    [J("Precio Gasolina 95 E85")] public string? PrecioGasolina95E85 { get; init; }

    [J("Precio Gasolina 98 E10")] public string? PrecioGasolina98E10 { get; init; }

    [J("Precio Gasolina 98 E5")] public string? PrecioGasolina98E5 { get; init; }

    [J("Precio Gasolina Renovable")] public string? PrecioGasolinaRenovable { get; init; }

    //[J("Precio Hidrogeno")] public string? PrecioHidrogeno { get; init; }

    //[J("Precio Metanol")] public string? PrecioMetanol { get; init; }

    //[J("% BioEtanol")] //public string? BioEtanol { get; init; }

    //[J("% Éster metílico")] //public string? EsterMetilico { get; init; }

    public decimal? GetProdById(Constants.ProductoPetroliferoId productoPetroliferoId)
    {
        return productoPetroliferoId switch
        {
            Constants.ProductoPetroliferoId.ADB => PrecioAdblue.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.AMO => PrecioAmoniaco.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.BGNC => PrecioBiogasNaturalComprimido.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.BGNL => PrecioBiogasNaturalLicuado.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.BIE => BioEtanol.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.BIO => PrecioBiodiesel.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.DREN => PrecioDieselRenovable.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.G95E10 => PrecioGasolina95E10.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.G95E25 => PrecioGasolina95E25.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.G95E5 => PrecioGasolina95E5.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.G95E5Plus => PrecioGasolina95E5Premium.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.G95E85 => PrecioGasolina95E85.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.G98E10 => PrecioGasolina98E10.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.G98E5 => PrecioGasolina98E5.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.GLP => PrecioGasesLicuadosDelPetróleo.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.GNC => PrecioGasNaturalComprimido.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.GNL => PrecioGasNaturalLicuado.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.GOA => PrecioGasoleoA.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.GOAPlus => PrecioGasoleoPremium.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.GOB => PrecioGasoleoB.ParseWithNumberFormatInfoES(),
            Constants.ProductoPetroliferoId.GREN => PrecioGasolinaRenovable.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.H2 => PrecioHidrogeno.ParseWithNumberFormatInfoES(),
            //Constants.ProductoPetroliferoId.MET => PrecioMetanol.ParseWithNumberFormatInfoES(),

            _ => throw new ArgumentOutOfRangeException(nameof(productoPetroliferoId), productoPetroliferoId, null),
        };
    }

    public IReadOnlyList<(Constants.ProductoPetroliferoId IdProducto, decimal Value)> AllProducts(
        IEnumerable<Constants.ProductoPetroliferoId>? petroleumProductsSelectedIds)
    {
        return [..
            from a in petroleumProductsSelectedIds ?? []
            let b = GetProdById(a)
            where b.HasValue
            select (a, b.Value)
        ];
    }
}
