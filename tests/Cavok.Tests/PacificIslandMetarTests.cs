namespace Cavok.Tests;

// The Pacific island loop. The French territories (Noumea NWWW, Tahiti Faa'a NTAA, Bora Bora
// NTTB; Iowa State Mesonet archive, 2026) show what French AUTO stations send that others do not:
// an unknown-amount ///CB or ///TCU group after /// layers, a sensor-outage form with a missing
// visibility, missing RVR and a bare // weather group, trends that carry gusts, visibility,
// weather and whole cloud groups (CB and TCU included), BECMG NSC, and no RMK section at all.
// Nadi (NFFN, Fiji, a human observer) and Rarotonga (NCRG, Cook Islands, the /// suffix on a
// layer) are live reports from aviationweather.gov on 2026-12-07, for contrast.
public class PacificIslandMetarTests
{
    [Fact]
    public void NoumeaSuffixedLayersWithUnknownAmountCbAndCloudTrend()
    {
        // Noumea, 28 February: three /// layers, then ///CB (a cumulonimbus with no amount or
        // height), and a TEMPO that carries a shower, a visibility and a whole cloud stack with
        // CB and TCU in it.
        Metar metar = Metar.Parse("METAR NWWW 280300Z AUTO 17012KT 9999 SCT018/// BKN027/// BKN032/// ///CB 28/24 Q1002 TEMPO 3000 SHRA BKN009 FEW020CB FEW030TCU");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(170, metar.Wind!.Direction);
        Assert.Equal(new Speed(12, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Equal(4, metar.Clouds.Count);
        Assert.Equal(CloudCover.Scattered, metar.Clouds[0].Cover);
        Assert.Equal(1800, metar.Clouds[0].HeightFeet);
        Assert.Equal(CloudCover.Broken, metar.Clouds[1].Cover);
        Assert.Equal(2700, metar.Clouds[1].HeightFeet);
        Assert.Equal(CloudCover.Broken, metar.Clouds[2].Cover);
        Assert.Equal(3200, metar.Clouds[2].HeightFeet);
        Assert.All(metar.Clouds.Take(3), layer => Assert.True(layer.IsTypeNotObservable));
        CloudLayer cb = metar.Clouds[3];
        Assert.Null(cb.Cover); // amount unknown
        Assert.Null(cb.HeightFeet); // height unknown
        Assert.Equal(CloudType.Cumulonimbus, cb.Type); // but the type is known
        Assert.False(cb.IsTypeNotObservable);
        Assert.Equal(28, metar.Temperature);
        Assert.Equal(24, metar.DewPoint);
        Assert.Equal(new Pressure(1002, PressureUnit.Hectopascals), metar.Pressure);

        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(3000, trend.Conditions!.Visibility!.Meters);
        WeatherPhenomenon shower = Assert.Single(trend.Conditions.Weather);
        Assert.Equal(WeatherDescriptor.Showers, shower.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(shower.Types));
        Assert.Equal(3, trend.Conditions.Clouds.Count);
        Assert.Equal(CloudCover.Broken, trend.Conditions.Clouds[0].Cover);
        Assert.Equal(900, trend.Conditions.Clouds[0].HeightFeet);
        Assert.Equal(CloudType.Cumulonimbus, trend.Conditions.Clouds[1].Type);
        Assert.Equal(CloudType.ToweringCumulus, trend.Conditions.Clouds[2].Type);

        Assert.Null(metar.Remarks); // French reports carry no RMK section
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // BKN027 is the lowest ceiling; the ///CB group has no height
    }

    [Fact]
    public void TahitiSensorOutageWithMissingVisibilityRvrAndWeather()
    {
        // Tahiti Faa'a, 3 April: the visibility sensor is out (////), the RVR is all slashes
        // (R04/////), the weather is the bare // token, and a ///CB is still reported.
        Metar metar = Metar.Parse("METAR NTAA 031000Z AUTO 09004KT 060V120 //// R04///// // FEW030/// ///CB 26/23 Q1011");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(90, metar.Wind!.Direction);
        Assert.Equal(new Speed(4, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(60, metar.Wind.VariableFrom);
        Assert.Equal(120, metar.Wind.VariableTo);
        Assert.True(metar.Visibility!.IsMissing);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("04", rvr.Runway);
        Assert.True(rvr.IsMissing);
        Assert.True(Assert.Single(metar.Weather).IsNotObservable);
        Assert.Equal(2, metar.Clouds.Count);
        Assert.Equal(CloudCover.Few, metar.Clouds[0].Cover);
        Assert.Equal(3000, metar.Clouds[0].HeightFeet);
        Assert.True(metar.Clouds[0].IsTypeNotObservable);
        Assert.Null(metar.Clouds[1].Cover);
        Assert.Null(metar.Clouds[1].HeightFeet);
        Assert.Equal(CloudType.Cumulonimbus, metar.Clouds[1].Type);
        Assert.Equal(26, metar.Temperature);
        Assert.Equal(23, metar.DewPoint);
        Assert.Equal(new Pressure(1011, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Null(metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // no visibility to report, so the FEW030 cloud decides
    }

    [Fact]
    public void TahitiTrendCarryingGustVisibilityAndThunderstorm()
    {
        // Tahiti Faa'a, 22 February: a calm-looking report whose TEMPO brings a 15 kt wind
        // gusting 25, 3,000 m and a thunderstorm with rain.
        Metar metar = Metar.Parse("METAR NTAA 220730Z AUTO 09004KT 060V120 9999 FEW046/// BKN220/// ///CB 28/23 Q1012 TEMPO 18015G25KT 3000 TSRA");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(4600, metar.Clouds[0].HeightFeet);
        Assert.Equal(CloudCover.Broken, metar.Clouds[1].Cover);
        Assert.Equal(22000, metar.Clouds[1].HeightFeet);
        Assert.Equal(CloudType.Cumulonimbus, metar.Clouds[2].Type);
        Assert.Equal(28, metar.Temperature);
        Assert.Equal(23, metar.DewPoint);

        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(180, trend.Conditions!.Wind!.Direction);
        Assert.Equal(new Speed(15, SpeedUnit.Knots), trend.Conditions.Wind.Speed);
        Assert.Equal(new Speed(25, SpeedUnit.Knots), trend.Conditions.Wind.Gust);
        Assert.Equal(3000, trend.Conditions.Visibility!.Meters);
        WeatherPhenomenon storm = Assert.Single(trend.Conditions.Weather);
        Assert.Equal(WeatherDescriptor.Thunderstorm, storm.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(storm.Types));
        Assert.Null(metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // the trend does not demote the current report
    }

    [Fact]
    public void NoumeaUnknownAmountTcuWithTempoShowerAndBecomingNoSignificantCloud()
    {
        // Noumea, 5 October: ///TCU after a /// layer, then two trends: a TEMPO light shower
        // with a visibility, and BECMG NSC, a trend that carries only a cloud condition.
        Metar metar = Metar.Parse("METAR NWWW 050200Z AUTO 13019KT 9999 FEW036/// ///TCU 27/17 Q1016 TEMPO 4000 -SHRA BECMG NSC");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(130, metar.Wind!.Direction);
        Assert.Equal(new Speed(19, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(2, metar.Clouds.Count);
        Assert.Equal(CloudCover.Few, metar.Clouds[0].Cover);
        Assert.Equal(3600, metar.Clouds[0].HeightFeet);
        Assert.True(metar.Clouds[0].IsTypeNotObservable);
        Assert.Null(metar.Clouds[1].Cover);
        Assert.Null(metar.Clouds[1].HeightFeet);
        Assert.Equal(CloudType.ToweringCumulus, metar.Clouds[1].Type);
        Assert.Equal(27, metar.Temperature);
        Assert.Equal(17, metar.DewPoint);

        Assert.Equal(2, metar.Trends.Count);
        Trend tempo = metar.Trends[0];
        Assert.Equal(TrendKind.Temporary, tempo.Kind);
        Assert.Equal(4000, tempo.Conditions!.Visibility!.Meters);
        WeatherPhenomenon shower = Assert.Single(tempo.Conditions.Weather);
        Assert.Equal(WeatherIntensity.Light, shower.Intensity);
        Assert.Equal(WeatherDescriptor.Showers, shower.Descriptor);
        Trend becoming = metar.Trends[1];
        Assert.Equal(TrendKind.Becoming, becoming.Kind);
        Assert.Equal(CloudCondition.NoSignificantCloud, becoming.Conditions!.CloudCondition);
        Assert.Null(metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void BoraBoraNcdWithThunderstormAndCumulonimbusInTheTrend()
    {
        // Bora Bora, 24 February: no cloud detected now, but the TEMPO brings a 15 kt wind gusting
        // 25, 1,500 m, a thunderstorm and a scattered cumulonimbus layer at 1,600 ft.
        Metar metar = Metar.Parse("METAR NTTB 242330Z AUTO 07009KT 9999 NCD 32/24 Q1011 TEMPO 11015G25KT 1500 TSRA SCT016CB");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(70, metar.Wind!.Direction);
        Assert.Equal(new Speed(9, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        Assert.Equal(CloudCondition.NoCloudDetected, metar.CloudCondition);
        Assert.Empty(metar.Clouds);
        Assert.Equal(32, metar.Temperature);
        Assert.Equal(24, metar.DewPoint);

        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(110, trend.Conditions!.Wind!.Direction);
        Assert.Equal(new Speed(25, SpeedUnit.Knots), trend.Conditions.Wind.Gust);
        Assert.Equal(1500, trend.Conditions.Visibility!.Meters);
        Assert.Equal(WeatherDescriptor.Thunderstorm, Assert.Single(trend.Conditions.Weather).Descriptor);
        CloudLayer cb = Assert.Single(trend.Conditions.Clouds);
        Assert.Equal(CloudCover.Scattered, cb.Cover);
        Assert.Equal(1600, cb.HeightFeet);
        Assert.Equal(CloudType.Cumulonimbus, cb.Type);
        Assert.Null(metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // NCD now; the trend's CB does not count
    }

    [Fact]
    public void NadiHumanReportWithFirmLayer()
    {
        Metar metar = Metar.Parse("METAR NFFN 070100Z 29015KT 9999 FEW030 30/20 Q1012 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.False(metar.IsAuto); // the loop's only human observer
        Assert.Equal(290, metar.Wind!.Direction);
        Assert.Equal(new Speed(15, SpeedUnit.Knots), metar.Wind.Speed);
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Few, layer.Cover);
        Assert.Equal(3000, layer.HeightFeet);
        Assert.False(layer.IsTypeNotObservable); // a human observer: no /// suffix
        Assert.Equal(30, metar.Temperature);
        Assert.Equal(20, metar.DewPoint);
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // few is never a ceiling
    }

    [Fact]
    public void RarotongaNzConventionWithTypeSuffix()
    {
        // The Cook Islands report in the NZ style: BKN030/// carries the /// type suffix even
        // though the territory is 3,000 km from Auckland.
        Metar metar = Metar.Parse("METAR NCRG 070100Z AUTO 08013KT 9999 BKN030/// 26/19 Q1014");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(80, metar.Wind!.Direction);
        Assert.Equal(new Speed(13, SpeedUnit.Knots), metar.Wind.Speed);
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Broken, layer.Cover);
        Assert.Equal(3000, layer.HeightFeet);
        Assert.True(layer.IsTypeNotObservable); // the NZ convention, far from New Zealand
        Assert.Equal(26, metar.Temperature);
        Assert.Equal(19, metar.DewPoint);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // a 3,000 ft ceiling is the top of the MVFR band
    }
}
