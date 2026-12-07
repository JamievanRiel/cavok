namespace Cavok.Tests;

// New Zealand AUTO stations. The cloud layers from the automatic stations carry the /// type
// suffix (BKN014///): the amount and height are measured but the type cannot be observed. (It is
// not specific to New Zealand: UK and French AUTO stations send it too.) Wellington is the windy
// one. Reports from aviationweather.gov (live, 2026-12-07) and the Iowa State Mesonet archive
// (2 and 5 January and 8 August 2026), with the date in each test's comment where it is not live.
public class NewZealandMetarTests
{
    [Fact]
    public void WellingtonNortherlyGaleWithRainAndUnknownCloudTypes()
    {
        // 8 August: a 33 kt northerly (020 degrees) gusting 48, rain with haze, 2,500 m, and
        // three layers with the /// type suffix stacked at 1,400, 2,100 and 2,700 ft.
        Metar metar = Metar.Parse("METAR NZWN 082330Z AUTO 02033G48KT 2500 RA HZ BKN014/// BKN021/// BKN027/// 12/11 Q1011");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(20, metar.Wind!.Direction);
        Assert.Equal(new Speed(33, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(48, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(2500, metar.Visibility!.Meters);
        Assert.Equal(2, metar.Weather.Count);
        Assert.Equal(WeatherType.Rain, Assert.Single(metar.Weather[0].Types));
        Assert.Equal(WeatherType.Haze, Assert.Single(metar.Weather[1].Types));
        Assert.Equal(3, metar.Clouds.Count);
        Assert.All(metar.Clouds, layer =>
        {
            Assert.True(layer.IsTypeNotObservable); // ///: the type cannot be observed, not "missing"
            Assert.NotNull(layer.HeightFeet);
        });
        Assert.Equal(1400, metar.Clouds[0].HeightFeet);
        Assert.Equal(CloudCover.Broken, metar.Clouds[0].Cover);
        Assert.Equal(12, metar.Temperature);
        Assert.Equal(11, metar.DewPoint);
        Assert.Equal(new Pressure(1011, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 2,500 m beats the 1,400 ft ceiling
    }

    [Fact]
    public void ChristchurchNortherlyCrossingNorth()
    {
        // Christchurch northerly: the variation 320V030 sweeps across 360 (the wrap-around case
        // for direction maths), and NCD (no cloud detected) with an 18-degree spread.
        Metar metar = Metar.Parse("METAR NZCH 070100Z AUTO 36018G28KT 320V030 9999 NCD 26/08 Q1002");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(360, metar.Wind!.Direction);
        Assert.Equal(new Speed(18, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(28, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(320, metar.Wind.VariableFrom);
        Assert.Equal(30, metar.Wind.VariableTo);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Empty(metar.Clouds);
        Assert.Equal(26, metar.Temperature);
        Assert.Equal(8, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void AucklandThunderstormWithCbOfUnknownAmountAndHeight()
    {
        // Auckland, 2 January: 2,600 m in +TSRA, haze on top, three ///-type layers and the fully
        // unknown convective group //////CB (a cumulonimbus somewhere, amount and height not
        // detectable).
        Metar metar = Metar.Parse("METAR NZAA 020500Z AUTO 30010KT 260V350 2600 +TSRA HZ FEW019/// SCT032/// BKN039/// //////CB 18/16 Q1004");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(300, metar.Wind!.Direction);
        Assert.Equal(260, metar.Wind.VariableFrom);
        Assert.Equal(350, metar.Wind.VariableTo);
        Assert.Equal(2600, metar.Visibility!.Meters);
        WeatherPhenomenon thunderstorm = metar.Weather[0];
        Assert.Equal(WeatherIntensity.Heavy, thunderstorm.Intensity);
        Assert.Equal(WeatherDescriptor.Thunderstorm, thunderstorm.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(thunderstorm.Types));
        Assert.Equal(WeatherType.Haze, Assert.Single(metar.Weather[1].Types));
        Assert.Equal(4, metar.Clouds.Count);
        CloudLayer cb = metar.Clouds[3];
        Assert.Null(cb.Cover); // amount unknown
        Assert.Null(cb.HeightFeet); // height unknown
        Assert.Equal(CloudType.Cumulonimbus, cb.Type); // but the type IS known
        Assert.False(cb.IsTypeNotObservable);
        Assert.Equal(18, metar.Temperature);
        Assert.Equal(16, metar.DewPoint);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 2,600 m decides over the 3,900 ft ceiling
    }

    [Fact]
    public void AucklandHeavyRainWithOneDegreeSpread()
    {
        // Auckland, 2 January, the hour after the thunderstorm: 17/16, a single degree of spread,
        // and heavy rain into an OVC029/// ceiling.
        Metar metar = Metar.Parse("METAR NZAA 020600Z AUTO 28010KT 240V310 2500 +RA HZ FEW015/// OVC029/// 17/16 Q1005");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(2500, metar.Visibility!.Meters);
        WeatherPhenomenon rain = metar.Weather[0];
        Assert.Equal(WeatherIntensity.Heavy, rain.Intensity);
        Assert.Equal(WeatherType.Rain, Assert.Single(rain.Types));
        Assert.Equal(CloudCover.Overcast, metar.Clouds[1].Cover);
        Assert.Equal(2900, metar.Clouds[1].HeightFeet);
        Assert.Equal(17, metar.Temperature);
        Assert.Equal(16, metar.DewPoint); // one degree of spread
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 2,500 m beats the 2,900 ft ceiling
    }

    [Fact]
    public void QueenstownVariableNorthwestWithGustySpread()
    {
        // Queenstown: the wind variation 230V130 sweeps back through north, the gust is more than
        // three times the mean, and the temperature and dew point are 19 degrees apart.
        Metar metar = Metar.Parse("METAR NZQN 070100Z AUTO 33007G24KT 230V130 9999 BKN090/// 24/05 Q0997");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(330, metar.Wind!.Direction);
        Assert.Equal(new Speed(7, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(24, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(230, metar.Wind.VariableFrom);
        Assert.Equal(130, metar.Wind.VariableTo); // the variation sweeps back through north
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Broken, layer.Cover);
        Assert.Equal(9000, layer.HeightFeet);
        Assert.True(layer.IsTypeNotObservable);
        Assert.Equal(24, metar.Temperature);
        Assert.Equal(5, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // 9,000 ft is no ceiling
    }

    [Fact]
    public void DunedinGustyNorthwesterlyWithLowQnh()
    {
        Metar metar = Metar.Parse("METAR NZDN 070100Z AUTO 33021G33KT 280V360 9999 SCT100/// 28/08 Q0992");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(330, metar.Wind!.Direction);
        Assert.Equal(new Speed(21, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(33, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(280, metar.Wind.VariableFrom);
        Assert.Equal(360, metar.Wind.VariableTo);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Equal(CloudCover.Scattered, Assert.Single(metar.Clouds).Cover);
        Assert.Equal(10000, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(28, metar.Temperature);
        Assert.Equal(8, metar.DewPoint);
        Assert.Equal(new Pressure(992, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void HamiltonRadiationFogWithZeroSpreadAndVerticalVisibility()
    {
        // Hamilton, 5 January 19:00Z (early morning, local): 450 m in fog, VV003, zero
        // temperature/dew spread, 3 kt. The classic radiation-fog setup.
        Metar metar = Metar.Parse("METAR NZHN 051900Z AUTO 19003KT 0450 FG VV003 15/15 Q1020");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(190, metar.Wind!.Direction);
        Assert.Equal(new Speed(3, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(450, metar.Visibility!.Meters);
        Assert.Null(metar.Visibility.Minimum);
        WeatherPhenomenon fog = Assert.Single(metar.Weather);
        Assert.Null(fog.Descriptor);
        Assert.Equal(WeatherType.Fog, Assert.Single(fog.Types));
        CloudLayer vv = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.VerticalVisibility, vv.Cover);
        Assert.Equal(300, vv.HeightFeet); // VV003: 300 ft of vertical visibility, no ceiling height
        Assert.Equal(15, metar.Temperature);
        Assert.Equal(15, metar.DewPoint); // saturated
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void HamiltonFogFormationAndDispersalPatches()
    {
        // Hamilton, 5 January 18:30Z, half an hour before the 450 m fog: fog patches (BCFG) with a
        // real cloud ceiling, OVC004.
        Metar metar = Metar.Parse("METAR NZHN 051830Z AUTO 20003KT 1800 BCFG OVC004/// 15/14 Q1020");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(1800, metar.Visibility!.Meters);
        WeatherPhenomenon patches = Assert.Single(metar.Weather);
        Assert.Equal(WeatherDescriptor.Patches, patches.Descriptor);
        Assert.Equal(WeatherType.Fog, Assert.Single(patches.Types));
        CloudLayer ceiling = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Overcast, ceiling.Cover);
        Assert.Equal(400, ceiling.HeightFeet);
        Assert.True(ceiling.IsTypeNotObservable);
        Assert.Equal(15, metar.Temperature);
        Assert.Equal(14, metar.DewPoint); // one degree from saturation
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 1,800 m in patches with a 400 ft ceiling
    }
}
