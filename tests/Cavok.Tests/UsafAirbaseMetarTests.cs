namespace Cavok.Tests;

// USAF airbase METARs from aviationweather.gov, December 2026.
//
// The "specialness" under test: USAF bases in Europe and Japan mix the ICAO body (metric
// visibility, CAVOK, Q-hPa) with US conventions (inHg altimeter, CLR, dense RMK sections ending
// in "$"). Offutt (Nebraska) is the pure-US baseline for comparison. Aviano even carries its
// colour state after RMK, which is remarks text, not a colour-code group.
public class UsafAirbaseMetarTests
{
    [Fact]
    public void OffuttStatuteMilesClrAndInchesOfMercury()
    {
        Metar metar = Metar.Parse("METAR KOFF 062355Z 31013G19KT 10SM CLR 05/M01 A3006 RMK AO2A SLP189 T00471013 10065 20046 52037 $");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal("KOFF", metar.Station);
        Assert.False(metar.IsAuto);
        Assert.Equal(310, metar.Wind!.Direction);
        Assert.Equal(new Speed(13, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(19, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(10, metar.Visibility!.StatuteMiles);
        Assert.Equal(CloudCondition.Clear, metar.CloudCondition);
        Assert.Empty(metar.Clouds);
        Assert.Equal(5, metar.Temperature);
        Assert.Equal(-1, metar.DewPoint);
        Assert.Equal(30.06, metar.Pressure!.Value.Value, 2);
        Assert.Equal(PressureUnit.InchesOfMercury, metar.Pressure.Value.Unit);
        Assert.Equal("AO2A SLP189 T00471013 10065 20046 52037 $", metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void LakenheathMetricVisibilityWithInchesOfMercury()
    {
        Metar metar = Metar.Parse("METAR EGUL 062355Z AUTO 00000KT 9999 OVC031 08/07 A3074 RMK AO2 SLP413 T00830071 10091 20082 401060081 58001 $");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal("EGUL", metar.Station);
        Assert.True(metar.IsAuto);
        Assert.True(metar.Wind!.IsCalm);
        Assert.Null(metar.Wind.Gust);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Null(metar.Visibility.StatuteMiles);
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Overcast, layer.Cover);
        Assert.Equal(3100, layer.HeightFeet);
        Assert.Equal(8, metar.Temperature);
        Assert.Equal(7, metar.DewPoint);
        Assert.Equal(30.74, metar.Pressure!.Value.Value, 2);
        Assert.Equal(PressureUnit.InchesOfMercury, metar.Pressure.Value.Unit);
        Assert.Equal("AO2 SLP413 T00830071 10091 20082 401060081 58001 $", metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // ceiling above 3,000 ft
    }

    [Fact]
    public void MildenhallMistAndOvercastInUSFormat()
    {
        Metar metar = Metar.Parse("METAR EGUN 062355Z AUTO 00000KT 9000 BR OVC032 08/07 A3073 RMK AO2 SLP410 T00830071 10093 20083 401070079 56001 $");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(9000, metar.Visibility!.Meters);
        Assert.Equal(WeatherType.Mist, Assert.Single(Assert.Single(metar.Weather).Types));
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Overcast, layer.Cover);
        Assert.Equal(3200, layer.HeightFeet);
        Assert.Equal(30.73, metar.Pressure!.Value.Value, 2);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void RamsteinSpeciWithLowVisibilityAndNegativeTemperatures()
    {
        Metar metar = Metar.Parse("SPECI ETAR 070035Z 06005KT 1200 OVC003 M02/M03 A3068 RMK AO2A SLP404 $");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(ReportType.Speci, metar.Type);
        Assert.Equal("ETAR", metar.Station);
        Assert.Equal(60, metar.Wind!.Direction);
        Assert.Equal(new Speed(5, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(1200, metar.Visibility!.Meters);
        Assert.Equal(300, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(-2, metar.Temperature);
        Assert.Equal(-3, metar.DewPoint);
        Assert.Equal(30.68, metar.Pressure!.Value.Value, 2);
        Assert.Equal("AO2A SLP404 $", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void SpangdahlemMetricRvrWithInchesOfMercury()
    {
        Metar metar = Metar.Parse("METAR ETAD 062355Z 09006KT 3600 R04/1400 BR OVC002 M03/M03 A3066 RMK AO2A VIS 3600V6000 SLP390 T10271033 10002 21039 50001");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(90, metar.Wind!.Direction);
        Assert.Equal(new Speed(6, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(3600, metar.Visibility!.Meters);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("04", rvr.Runway);
        Assert.Equal(1400, rvr.Value);
        Assert.False(rvr.IsFeet); // European RVR is metres, even at a USAF base
        Assert.Equal(1400, rvr.ValueMeters);
        Assert.Equal(200, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(-3, metar.Temperature);
        Assert.Equal(-3, metar.DewPoint);
        Assert.Equal(30.66, metar.Pressure!.Value.Value, 2);
        Assert.Equal("AO2A VIS 3600V6000 SLP390 T10271033 10002 21039 50001", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void AvianoCavokBodyWithColourStateInsideRemarks()
    {
        Metar metar = Metar.Parse("METAR LIPA 051755Z 04007KT CAVOK 03/01 Q1031 RMK SKC VIS MIN 9999 WIND THR05 /////KT WIND THR23 /////KT A3045 BLU");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal("LIPA", metar.Station);
        Assert.Equal(40, metar.Wind!.Direction);
        Assert.Equal(new Speed(7, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(metar.IsCavok);
        Assert.Null(metar.Visibility);
        Assert.Equal(3, metar.Temperature);
        Assert.Equal(1, metar.DewPoint);
        Assert.Equal(new Pressure(1031, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal("SKC VIS MIN 9999 WIND THR05 /////KT WIND THR23 /////KT A3045 BLU", metar.Remarks);
        Assert.Empty(metar.ColorCodes); // BLU is inside RMK, so it stays remark text
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void YokotaSpeciWithVariableCeilingRemark()
    {
        // Yokota: SM visibility and a US-style variable-ceiling remark (CIG 006V009) in a SPECI.
        Metar metar = Metar.Parse("SPECI RJTY 070015Z 01005KT 10SM BKN006 OVC010 13/11 A3017 RMK AO2A CIG 006V009 SLP221");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(ReportType.Speci, metar.Type);
        Assert.Equal("RJTY", metar.Station);
        Assert.Equal(10, metar.Wind!.Direction);
        Assert.Equal(new Speed(5, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(10, metar.Visibility!.StatuteMiles);
        Assert.Equal(2, metar.Clouds.Count);
        Assert.Equal(CloudCover.Broken, metar.Clouds[0].Cover);
        Assert.Equal(600, metar.Clouds[0].HeightFeet);
        Assert.Equal(CloudCover.Overcast, metar.Clouds[1].Cover);
        Assert.Equal(1000, metar.Clouds[1].HeightFeet);
        Assert.Equal(13, metar.Temperature);
        Assert.Equal(11, metar.DewPoint);
        Assert.Equal(30.17, metar.Pressure!.Value.Value, 2);
        Assert.Equal("AO2A CIG 006V009 SLP221", metar.Remarks);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 600 ft ceiling
    }
}
