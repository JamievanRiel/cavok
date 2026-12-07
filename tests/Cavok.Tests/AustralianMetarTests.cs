namespace Cavok.Tests;

// The Australian loop, live reports from aviationweather.gov on 2026-12-07, plus two Alice
// Springs reports from the Iowa State Mesonet archive (2 and 7 January 2026).
// The Australian convention under test: AUTO stations emit the bare "//" token (weather not
// observable) between visibility and the cloud group, which must parse as a not-observable
// phenomenon rather than an error. Perth and Sydney are the loop's only human stations (no
// AUTO), and Canberra is the exception among the AUTO reports: it sends a real weather group
// (-SHRA) where the others send "//".
public class AustralianMetarTests
{
    [Fact]
    public void DarwinNotObservableWeatherWithVariableWind()
    {
        Metar metar = Metar.Parse("METAR YPDN 070100Z AUTO 22005KT 180V260 9999 // NCD 33/26 Q1011");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(220, metar.Wind!.Direction);
        Assert.Equal(180, metar.Wind.VariableFrom);
        Assert.Equal(260, metar.Wind.VariableTo);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        WeatherPhenomenon notObservable = Assert.Single(metar.Weather);
        Assert.True(notObservable.IsNotObservable); // AU "//": weather not observable
        Assert.Empty(notObservable.Types); // a marker, not a phenomenon: no type, no descriptor
        Assert.Null(notObservable.Descriptor);
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Equal(33, metar.Temperature);
        Assert.Equal(26, metar.DewPoint); // 7-degree spread
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void BrisbaneNotObservableWeatherWithNcd()
    {
        Metar metar = Metar.Parse("METAR YBBN 070100Z AUTO 03014KT 9999 // NCD 28/23 Q1015");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(30, metar.Wind!.Direction);
        Assert.Equal(new Speed(14, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(Assert.Single(metar.Weather).IsNotObservable);
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Equal(28, metar.Temperature);
        Assert.Equal(23, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void GoldCoastFreshNortherly()
    {
        Metar metar = Metar.Parse("METAR YBCG 070100Z AUTO 36018KT 9999 // NCD 29/21 Q1014");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(360, metar.Wind!.Direction);
        Assert.Equal(new Speed(18, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(Assert.Single(metar.Weather).IsNotObservable);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(21, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void SydneyStrongSoutherlyWithLowCeiling()
    {
        // The human station of the east coast run: 30 kt southerly, 8,000 m, a 2,000 ft ceiling.
        Metar metar = Metar.Parse("METAR YSSY 070100Z 17030KT 8000 FEW014 SCT015 BKN020 19/14 Q1017");

        Assert.Empty(metar.Diagnostics);
        Assert.False(metar.IsAuto);
        Assert.Equal(170, metar.Wind!.Direction);
        Assert.Equal(new Speed(30, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(8000, metar.Visibility!.Meters);
        Assert.Empty(metar.Weather); // and no "//" either: the observer saw nothing to report
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(CloudCover.Broken, metar.Clouds[2].Cover);
        Assert.Equal(2000, metar.Clouds[2].HeightFeet);
        Assert.Equal(19, metar.Temperature);
        Assert.Equal(14, metar.DewPoint);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 8,000 m and a 2,000 ft ceiling are both MVFR
    }

    [Fact]
    public void MelbourneAutoSpeciWithNotObservableWeatherBeforeCloudLayer()
    {
        // "//" followed directly by a cloud layer (BKN048) instead of NCD.
        Metar metar = Metar.Parse("SPECI YMML 070112Z AUTO 17019KT 9999 // BKN048 16/03 Q1025");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(ReportType.Speci, metar.Type);
        Assert.True(metar.IsAuto); // even a SPECI can be automatic
        Assert.Equal(170, metar.Wind!.Direction);
        Assert.True(Assert.Single(metar.Weather).IsNotObservable);
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Broken, layer.Cover);
        Assert.Equal(4800, layer.HeightFeet);
        Assert.Equal(new Speed(19, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(16, metar.Temperature);
        Assert.Equal(3, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // 4,800 ft is above the ceiling line
    }

    [Fact]
    public void CanberraAutoWithRealShowerAndHighCeiling()
    {
        // The odd one out of the AUTO reports: a real weather group (-SHRA) where the others
        // send "//". BKN105 is still a ceiling, just a very high one.
        Metar metar = Metar.Parse("METAR YSCB 070100Z AUTO 15013KT 9999 -SHRA FEW023 SCT059 BKN105 16/10 Q1018");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(150, metar.Wind!.Direction);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        WeatherPhenomenon shower = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.Light, shower.Intensity);
        Assert.Equal(WeatherDescriptor.Showers, shower.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(shower.Types));
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(2300, metar.Clouds[0].HeightFeet);
        Assert.Equal(5900, metar.Clouds[1].HeightFeet);
        Assert.Equal(CloudCover.Broken, metar.Clouds[2].Cover);
        Assert.Equal(10500, metar.Clouds[2].HeightFeet);
        Assert.Equal(16, metar.Temperature);
        Assert.Equal(10, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // 10,500 ft ceiling, 10 km
    }

    [Fact]
    public void AdelaideDrySoutheasterly()
    {
        Metar metar = Metar.Parse("METAR YPAD 070100Z AUTO 13015KT 9999 // NCD 19/02 Q1025");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(130, metar.Wind!.Direction);
        Assert.Equal(new Speed(15, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(Assert.Single(metar.Weather).IsNotObservable);
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Equal(19, metar.Temperature);
        Assert.Equal(2, metar.DewPoint); // a 17-degree spread
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void PerthHumanSpeciCavok()
    {
        // The loop's other human station (with Sydney): a SPECI with CAVOK and no AUTO flag.
        Metar metar = Metar.Parse("SPECI YPPH 070107Z 07016KT CAVOK 29/15 Q1012");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(ReportType.Speci, metar.Type);
        Assert.False(metar.IsAuto);
        Assert.Equal(70, metar.Wind!.Direction);
        Assert.Equal(new Speed(16, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(metar.IsCavok);
        Assert.Null(metar.Visibility);
        Assert.Empty(metar.Weather);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(15, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void AliceSpringsDesertHeat()
    {
        // Alice Springs (YBAS): 37 degrees over bare NCD sky with a 27-degree spread.
        Metar metar = Metar.Parse("METAR YBAS 070100Z AUTO 11006KT 9999 // NCD 37/10 Q1016");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(110, metar.Wind!.Direction);
        Assert.Equal(new Speed(6, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(Assert.Single(metar.Weather).IsNotObservable);
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Equal(37, metar.Temperature);
        Assert.Equal(10, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void AliceSpringsHeatWithThirtyFourDegreeSpread()
    {
        // 7 January 2026: 41 degrees against a 7-degree dew point, a 34-degree spread, and a
        // variable light nor'easter. The Australian interior at its driest.
        Metar metar = Metar.Parse("METAR YBAS 070600Z AUTO 02009KT 010V070 9999 // NCD 41/07 Q1008");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(20, metar.Wind!.Direction);
        Assert.Equal(10, metar.Wind.VariableFrom);
        Assert.Equal(70, metar.Wind.VariableTo);
        Assert.True(Assert.Single(metar.Weather).IsNotObservable);
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Equal(41, metar.Temperature);
        Assert.Equal(7, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void AliceSpringsHazeWithNoCloud()
    {
        // 2 January 2026, Red Centre haze: 3,600 m under NCD. No cloud at all, visibility down, and
        // the weather group is real haze (HZ) rather than the usual AU not-observable token.
        Metar metar = Metar.Parse("METAR YBAS 022200Z AUTO 26006KT 3600 HZ NCD 30/05 Q1011");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(260, metar.Wind!.Direction);
        Assert.Equal(new Speed(6, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(3600, metar.Visibility!.Meters);
        Assert.Equal(WeatherType.Haze, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Empty(metar.Clouds);
        Assert.Equal(30, metar.Temperature);
        Assert.Equal(5, metar.DewPoint);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 3,600 m is under 3 SM
    }
}
