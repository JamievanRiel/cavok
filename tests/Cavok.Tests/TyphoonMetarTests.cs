namespace Cavok.Tests;

// A typhoon in October 2026: raw reports pulled from the Iowa State Mesonet archive.
//
// Guam (Andersen AFB, PGUA) had gusts near 60 kt on 17 October; Ishigaki (ROIG) and Naha (ROAH)
// were hit on 23 October, along with Kadena (RODN). Guam and Kadena report in US format; the
// Japanese stations report in ICAO format with metric RVR. These are the stress cases for both
// conventions: sub-statute-mile visibilities, VV, variable RVR in feet, gusts near 60 kt,
// convective TCU suffixes, and a sensor outage under a typhoon.
public class TyphoonMetarTests
{
    [Fact]
    public void GuamPeakWindHeavyRainAndLowCeiling()
    {
        Metar metar = Metar.Parse("PGUA 171739Z AUTO 09038G57KT 1/2SM +RA FG OVC003 26/25 A2920 RMK AO2 LTG DSNT S RAE1655RAB05E11RAB13E15RAB24 SLP878 RVRNO $");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(90, metar.Wind!.Direction);
        Assert.Equal(new Speed(38, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(57, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(0.5, metar.Visibility!.StatuteMiles);
        Assert.Equal(2, metar.Weather.Count);
        Assert.Equal(WeatherIntensity.Heavy, metar.Weather[0].Intensity);
        Assert.Equal(WeatherType.Rain, Assert.Single(metar.Weather[0].Types));
        Assert.Equal(WeatherType.Fog, Assert.Single(metar.Weather[1].Types));
        Assert.Equal(300, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(26, metar.Temperature);
        Assert.Equal(25, metar.DewPoint);
        Assert.Equal(29.20, metar.Pressure!.Value.Value, 2);
        Assert.Equal("AO2 LTG DSNT S RAE1655RAB05E11RAB13E15RAB24 SLP878 RVRNO $", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void GuamVerticalVisibilityInFog()
    {
        Metar metar = Metar.Parse("PGUA 171841Z AUTO 10040G52KT 1/2SM FG VV003 26/25 A2924 RMK AO2 LTG DSNT SW RAE1755RAB32E41 SLP891 RVRNO $");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(100, metar.Wind!.Direction);
        Assert.Equal(new Speed(52, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(0.5, metar.Visibility!.StatuteMiles);
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.VerticalVisibility, layer.Cover);
        Assert.Equal(300, layer.HeightFeet); // VV003: 0 ft is wrong, the height is known
        Assert.Equal(WeatherType.Fog, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(26, metar.Temperature);
        Assert.Equal(25, metar.DewPoint);
        Assert.Equal("AO2 LTG DSNT SW RAE1755RAB32E41 SLP891 RVRNO $", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void GuamVariableRvrInFeetWithFractionalVisibility()
    {
        Metar metar = Metar.Parse("PGUA 172034Z AUTO 14035G50KT 3/8SM R06R/1600V2400FT FG OVC004 25/24 A2941 RMK AO2 RAB1955E1958RAB1959E04 PRESRR SLP949");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(140, metar.Wind!.Direction);
        Assert.Equal(0.375, metar.Visibility!.StatuteMiles);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("06R", rvr.Runway);
        Assert.True(rvr.IsFeet); // US RVR is feet, unlike the European metres at ETAD
        Assert.Equal(1600, rvr.Value);
        Assert.Equal(2400, rvr.VariableMax);
        Assert.Equal(1600 * 0.3048, rvr.ValueMeters!.Value, 1);
        Assert.Null(rvr.Tendency);
        Assert.Equal(WeatherType.Fog, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(25, metar.Temperature);
        Assert.Equal(24, metar.DewPoint);
        Assert.Equal("AO2 RAB1955E1958RAB1959E04 PRESRR SLP949", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void GuamSensorOutageWithMissingMarkersIsAKnownParserGap()
    {
        // Guam, 17 October: with the sensors down the station sends "/ M M M M" where the wind,
        // visibility and temperature groups belong. The US "M" for missing is not part of the
        // grammar the parser knows, so each marker is an unknown group. The diagnostics pin that
        // gap until the parser learns it; the pressure and the remarks still parse. It is the
        // only report of its kind among the 1,810 archived for these four stations on 15-25 October.
        Metar metar = Metar.Parse("PGUA 171907Z AUTO / M M M M A2927 RMK AO2 LTG DSNT SW RAE06 SLPNO ALSTG ESTMD RVRNO PWINO VISNO RWY24L $");

        Assert.Equal(new[] { "/", "M", "M", "M", "M" }, metar.Diagnostics.Select(diagnostic => diagnostic.Token));
        Assert.All(metar.Diagnostics, diagnostic => Assert.Equal(DiagnosticCode.UnknownGroup, diagnostic.Code));
        Assert.True(metar.IsAuto);
        Assert.Null(metar.Wind);
        Assert.Null(metar.Visibility);
        Assert.Empty(metar.Clouds);
        Assert.Null(metar.Temperature);
        Assert.Null(metar.DewPoint);
        Assert.Equal(29.27, metar.Pressure!.Value.Value, 2);
        Assert.Equal(PressureUnit.InchesOfMercury, metar.Pressure.Value.Unit);
        Assert.False(metar.IsCavok);
        Assert.Equal("AO2 LTG DSNT SW RAE06 SLPNO ALSTG ESTMD RVRNO PWINO VISNO RWY24L $", metar.Remarks);
    }

    [Fact]
    public void IshigakiGaleWithMetricVariableRvr()
    {
        Metar metar = Metar.Parse("ROIG 230600Z 12049G71KT 0800 R04/0500V0750U +SHRA FEW004 SCT008 BKN013 FEW025TCU 25/25 Q0980");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(120, metar.Wind!.Direction);
        Assert.Equal(new Speed(49, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(71, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(800, metar.Visibility!.Meters);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.False(rvr.IsFeet); // Japanese RVR is metres
        Assert.Equal(500, rvr.Value);
        Assert.Equal(750, rvr.VariableMax);
        Assert.Equal(RvrTendency.Up, rvr.Tendency);
        WeatherPhenomenon shower = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.Heavy, shower.Intensity);
        Assert.Equal(WeatherDescriptor.Showers, shower.Descriptor);
        Assert.Equal(4, metar.Clouds.Count);
        Assert.Equal(CloudType.ToweringCumulus, metar.Clouds[3].Type);
        Assert.Equal(2500, metar.Clouds[3].HeightFeet);
        Assert.Equal(25, metar.Temperature);
        Assert.Equal(25, metar.DewPoint);
        Assert.Equal(new Pressure(980, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void NahaTcuSuffixOnThreeDigitHeight()
    {
        // FEW025TCU: the convective suffix follows a three-digit height group, and the layer
        // after it (BKN031) must still parse as the ceiling.
        Metar metar = Metar.Parse("ROAH 230000Z 11025G35KT 9999 SHRA FEW016 SCT020 FEW025TCU BKN031 29/26 Q1008");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(110, metar.Wind!.Direction);
        Assert.Equal(new Speed(35, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Equal(WeatherDescriptor.Showers, Assert.Single(metar.Weather).Descriptor);
        Assert.Equal(4, metar.Clouds.Count);
        CloudLayer tcu = metar.Clouds[2];
        Assert.Equal(CloudCover.Few, tcu.Cover);
        Assert.Equal(2500, tcu.HeightFeet);
        Assert.Equal(CloudType.ToweringCumulus, tcu.Type);
        CloudLayer ceiling = metar.Clouds[3];
        Assert.Equal(CloudCover.Broken, ceiling.Cover);
        Assert.Equal(3100, ceiling.HeightFeet);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(26, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // ceiling above 3,000 ft
    }

    [Fact]
    public void NahaWindShearOnRunway()
    {
        Metar metar = Metar.Parse("ROAH 230100Z 11023KT 9999 SHRA FEW017 SCT020 BKN043 29/26 Q1008 WS R18R");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(110, metar.Wind!.Direction);
        Assert.Equal(new Speed(23, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(26, metar.DewPoint);
        Assert.Equal(new Pressure(1008, PressureUnit.Hectopascals), metar.Pressure);
        WindShear shear = Assert.Single(metar.WindShear);
        Assert.False(shear.AllRunways);
        Assert.Equal("18R", shear.Runway); // the WS group after the pressure is not remarks
        Assert.Null(metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void KadenaGustyWindWithVariationInUsFormat()
    {
        Metar metar = Metar.Parse("RODN 231955Z 13020G27KT 100V160 10SM FEW013 BKN016 OVC020 28/26 A2973 RMK PK WND 12030/1936 RAE1926RAB1929E1931DZB1931E1937RAB1937E1939DZB1940E1941RAB1941E1943DZB1943E1950RAB1950E1951 CIG 020V027 OVC V SCT CIG 016 RWY23 SLP068 P0004 60006 T02770255 55004");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(130, metar.Wind!.Direction);
        Assert.Equal(new Speed(20, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(27, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(100, metar.Wind.VariableFrom);
        Assert.Equal(160, metar.Wind.VariableTo);
        Assert.Equal(10, metar.Visibility!.StatuteMiles);
        Assert.Equal(28, metar.Temperature);
        Assert.Equal(26, metar.DewPoint);
        Assert.Equal(29.73, metar.Pressure!.Value.Value, 2);
        Assert.Equal("PK WND 12030/1936 RAE1926RAB1929E1931DZB1931E1937RAB1937E1939DZB1940E1941RAB1941E1943DZB1943E1950RAB1950E1951 CIG 020V027 OVC V SCT CIG 016 RWY23 SLP068 P0004 60006 T02770255 55004", metar.Remarks);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // the BKN016 layer is a 1,600 ft ceiling
    }
}
