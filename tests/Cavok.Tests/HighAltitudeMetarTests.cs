namespace Cavok.Tests;

// High-altitude stations: Denver (5,434 ft), Gunnison (7,680 ft) and Broomfield in Colorado, and
// Lhasa (11,713 ft) on the Tibetan plateau, captured from aviationweather.gov (the US reports on
// 2026-12-07, Lhasa's is dated the 15th). The quirks under test: a very high ceiling (BKN200,
// 20,000 ft above ground), the FZRANO sensor remark with the $ maintenance flag, a report with
// no RMK section at all, and Lhasa's metres-per-second wind with a positive temperature over a
// negative dew point. Altitude itself plays no part, the parser knows nothing about station
// elevation.
public class HighAltitudeMetarTests
{
    [Fact]
    public void DenverHighCeilingAndNegativeTemperatures()
    {
        Metar metar = Metar.Parse("METAR KDEN 070053Z 20006KT 10SM BKN200 M05/M08 A3024 RMK AO2 SLP270 T10501078 $");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal("KDEN", metar.Station);
        Assert.Equal(200, metar.Wind!.Direction);
        Assert.Equal(new Speed(6, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(10, metar.Visibility!.StatuteMiles);
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Broken, layer.Cover);
        Assert.Equal(20000, layer.HeightFeet); // BKN200: a 20,000 ft ceiling above ground level
        Assert.Equal(-5, metar.Temperature);
        Assert.Equal(-8, metar.DewPoint);
        Assert.Equal(30.24, metar.Pressure!.Value.Value, 2);
        Assert.Equal(PressureUnit.InchesOfMercury, metar.Pressure.Value.Unit);
        Assert.Equal("AO2 SLP270 T10501078 $", metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void GunnisonOvercastWithFreezingRainSensorOff()
    {
        Metar metar = Metar.Parse("METAR KGUC 070056Z AUTO 03006KT 10SM OVC050 M02/M07 A3021 RMK AO2 SLP278 T10221067 FZRANO $");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(30, metar.Wind!.Direction);
        Assert.Equal(new Speed(6, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(5000, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(-2, metar.Temperature);
        Assert.Equal(-7, metar.DewPoint);
        Assert.Equal(30.21, metar.Pressure!.Value.Value, 2);
        Assert.Equal("AO2 SLP278 T10221067 FZRANO $", metar.Remarks); // the $ terminator stays remarks text
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void BroomfieldClearWithNoRemarks()
    {
        Metar metar = Metar.Parse("METAR KBJC 070045Z 26004KT 10SM CLR M03/M07 A3024");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(260, metar.Wind!.Direction);
        Assert.Equal(new Speed(4, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(CloudCondition.Clear, metar.CloudCondition);
        Assert.Empty(metar.Clouds);
        Assert.Null(metar.Remarks); // no RMK token: remarks stay null, not empty text
        Assert.Equal(30.24, metar.Pressure!.Value.Value, 2);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void LhasaTibetanPlateauCavokWithMpsWind()
    {
        // Lhasa, 11,713 ft: Chinese format with winds in metres per second, CAVOK with a variable
        // wind direction, and the extreme temp/dew spread of plateau air (12/M18, 30 degrees).
        Metar metar = Metar.Parse("METAR ZULS 151800Z 23007MPS 190V260 CAVOK 12/M18 Q1016 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(230, metar.Wind!.Direction);
        Assert.Equal(new Speed(7, SpeedUnit.MetersPerSecond), metar.Wind.Speed);
        Assert.Equal(190, metar.Wind.VariableFrom);
        Assert.Equal(260, metar.Wind.VariableTo);
        Assert.True(metar.IsCavok);
        Assert.Null(metar.Visibility);
        Assert.Equal(12, metar.Temperature);
        Assert.Equal(-18, metar.DewPoint);
        Assert.Equal(new Pressure(1016, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }
}
