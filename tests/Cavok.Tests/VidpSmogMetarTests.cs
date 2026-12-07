namespace Cavok.Tests;

// Delhi (VIDP) in fog, haze and dust; raw reports from the Iowa State Mesonet archive, with the
// date in each test's comment. Every Delhi report that carries an RVR carries four of them (2,295
// of 16,259 in 2026), and the designators change with the runway direction in use
// (R28/R27/R29R/R29L in most reports, R10/R09/R11L/R11R in others).
//
// Why Delhi: its smog. A METAR has no code for smog; it is reported as haze (HZ, in 9,580 of the
// 16,259 reports of 2026) or, rarely, smoke (FU, 29 reports), usually under a no-significant-cloud
// sky (NSC, 6,902 reports), so the flight category often comes from visibility alone. The worst
// visibilities of the year are January fog (down to 50 m), not smog, and the tests below cover
// both: haze and mist in November, and the dense fog that goes with it.
public class VidpSmogMetarTests
{
    [Fact]
    public void ShallowFogWithFourRvrsAndNoSignificantCloud()
    {
        // 8 November, 02:00Z: 800 m under MIFG with a calm wind, four RVRs, and NSC, so the
        // ceiling is genuinely absent and the visibility decides the flight category alone.
        Metar metar = Metar.Parse("VIDP 080200Z 00000KT 0800 R28/1800 R27/1700 R29R/1600 R29L/1400 MIFG NSC 20/17 Q1017 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.Wind!.IsCalm);
        Assert.Equal(800, metar.Visibility!.Meters);
        Assert.Equal(new[] { "28", "27", "29R", "29L" }, metar.RunwayVisualRanges.Select(rvr => rvr.Runway));
        Assert.Equal(new int?[] { 1800, 1700, 1600, 1400 }, metar.RunwayVisualRanges.Select(rvr => rvr.Value));
        Assert.All(metar.RunwayVisualRanges, rvr => Assert.False(rvr.IsFeet));
        WeatherPhenomenon shallowFog = Assert.Single(metar.Weather);
        Assert.Equal(WeatherDescriptor.Shallow, shallowFog.Descriptor);
        Assert.Equal(WeatherType.Fog, Assert.Single(shallowFog.Types));
        Assert.Equal(CloudCondition.NoSignificantCloud, metar.CloudCondition);
        Assert.Empty(metar.Clouds);
        Assert.Equal(20, metar.Temperature);
        Assert.Equal(17, metar.DewPoint);
        Assert.Equal(new Pressure(1017, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 800 m is under 1 SM; NSC leaves no ceiling
    }

    [Fact]
    public void HazeWithFourRvrsAboveTheReportingLimit()
    {
        // 17 November, 01:30Z: 2,000 m in haze and all four RVRs above the 2,000 m reporting limit.
        Metar metar = Metar.Parse("VIDP 170130Z 26003KT 2000 R28/P2000 R27/P2000 R29R/P2000 R29L/P2000 HZ NSC 15/09 Q1015 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(260, metar.Wind!.Direction);
        Assert.Equal(new Speed(3, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(2000, metar.Visibility!.Meters);
        Assert.Equal(4, metar.RunwayVisualRanges.Count);
        Assert.All(metar.RunwayVisualRanges, rvr =>
        {
            Assert.Equal(RvrQualifier.Above, rvr.Qualifier);
            Assert.Equal(2000, rvr.Value);
        });
        Assert.Equal(WeatherType.Haze, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(CloudCondition.NoSignificantCloud, metar.CloudCondition);
        Assert.Equal(15, metar.Temperature);
        Assert.Equal(9, metar.DewPoint);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 2,000 m is about 1.2 SM, between 1 and 3 SM; no ceiling
    }

    [Fact]
    public void TempoTrendCarriesVisibilityAndShallowFog()
    {
        // 8 November, 01:00Z: mist at 1,300 m now, and a TEMPO that brings 800 m and shallow fog.
        Metar metar = Metar.Parse("VIDP 080100Z 00000KT 1300 R28/P2000 R27/P2000 R29R/P2000 R29L/P2000 BR NSC 18/16 Q1016 TEMPO 0800 MIFG");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.Wind!.IsCalm);
        Assert.Equal(1300, metar.Visibility!.Meters);
        Assert.Equal(WeatherType.Mist, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(18, metar.Temperature);
        Assert.Equal(16, metar.DewPoint);
        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(800, trend.Conditions!.Visibility!.Meters);
        WeatherPhenomenon shallowFog = Assert.Single(trend.Conditions.Weather);
        Assert.Equal(WeatherDescriptor.Shallow, shallowFog.Descriptor);
        Assert.Equal(WeatherType.Fog, Assert.Single(shallowFog.Types));
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 1,300 m is under 1 SM; the trend does not change it
    }

    [Fact]
    public void BecomingTrendCarriesVisibilityAndHaze()
    {
        // 8 November, 05:00Z: haze at 1,300 m, becoming 1,500 m in haze.
        Metar metar = Metar.Parse("VIDP 080500Z 13005KT 1300 R28/P2000 R27/P2000 R29R/P2000 R29L/P2000 HZ NSC 26/15 Q1018 BECMG 1500 HZ");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(130, metar.Wind!.Direction);
        Assert.Equal(new Speed(5, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(WeatherType.Haze, Assert.Single(Assert.Single(metar.Weather).Types));
        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Becoming, trend.Kind);
        Assert.Equal(1500, trend.Conditions!.Visibility!.Meters);
        Assert.Equal(WeatherType.Haze, Assert.Single(Assert.Single(trend.Conditions.Weather).Types));
        Assert.Equal(26, metar.Temperature);
        Assert.Equal(15, metar.DewPoint);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 1,300 m is under 1 SM
    }

    [Fact]
    public void DenseJanuaryFogWithUnknownVerticalVisibilityAndFourRvrs()
    {
        // 15 January, 01:30Z: 50 m in fog with four different RVRs, a variable wind, and VV///,
        // a vertical visibility whose height is not reported. It is a vertical-visibility layer
        // with no height, not a zero-foot ceiling. About 300 January reports are under 1,000 m.
        Metar metar = Metar.Parse("VIDP 150130Z 28005KT 240V340 0050 R28/0225 R27/0375 R29R/0175 R29L/0150 FG VV/// 05/05 Q1018 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(280, metar.Wind!.Direction);
        Assert.Equal(240, metar.Wind.VariableFrom);
        Assert.Equal(340, metar.Wind.VariableTo);
        Assert.Equal(50, metar.Visibility!.Meters);
        Assert.Equal(new[] { "28", "27", "29R", "29L" }, metar.RunwayVisualRanges.Select(rvr => rvr.Runway));
        Assert.Equal(new int?[] { 225, 375, 175, 150 }, metar.RunwayVisualRanges.Select(rvr => rvr.Value));
        Assert.Equal(WeatherType.Fog, Assert.Single(Assert.Single(metar.Weather).Types));
        CloudLayer vv = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.VerticalVisibility, vv.Cover);
        Assert.Null(vv.HeightFeet);
        Assert.Equal(5, metar.Temperature);
        Assert.Equal(5, metar.DewPoint); // saturated
        Assert.Equal(new Pressure(1018, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 50 m
    }

    [Fact]
    public void FogOnTheEasternRunwaysWithDifferentRvrs()
    {
        // 8 November, 23:30Z: 350 m in calm fog, the night of the month's worst visibility. The
        // other runway direction is in use, so the four RVRs are for R10, R09, R11L and R11R, and
        // they differ widely across the airport (350 to 1,000 m).
        Metar metar = Metar.Parse("VIDP 082330Z 00000KT 0350 R10/0550 R09/0350 R11L/1000 R11R/0700 FG NSC 19/17 Q1017 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.Wind!.IsCalm);
        Assert.Equal(350, metar.Visibility!.Meters);
        Assert.Equal(new[] { "10", "09", "11L", "11R" }, metar.RunwayVisualRanges.Select(rvr => rvr.Runway));
        Assert.Equal(new int?[] { 550, 350, 1000, 700 }, metar.RunwayVisualRanges.Select(rvr => rvr.Value));
        Assert.Equal(WeatherType.Fog, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(CloudCondition.NoSignificantCloud, metar.CloudCondition);
        Assert.Equal(19, metar.Temperature);
        Assert.Equal(17, metar.DewPoint);
        Assert.Equal(new Pressure(1017, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 350 m; NSC leaves no ceiling
    }

    [Fact]
    public void ThunderstormWithFourRvrsAndTempoThunderstormWind()
    {
        // 1 January, 00:00Z: a light thunderstorm with rain at 500 m, four RVRs, a CB layer, and
        // a TEMPO that carries a 10 kt wind, 350 m and a full thunderstorm.
        Metar metar = Metar.Parse("VIDP 010000Z 09009KT 0500 R10/1800 R09/1900 R11L/1800 R11R/1800 -TSRA SCT035 FEW040CB SCT090 11/10 Q1012 TEMPO 20010KT 0350 TSRA");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(90, metar.Wind!.Direction);
        Assert.Equal(new Speed(9, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(500, metar.Visibility!.Meters);
        Assert.Equal(new int?[] { 1800, 1900, 1800, 1800 }, metar.RunwayVisualRanges.Select(rvr => rvr.Value));
        WeatherPhenomenon storm = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.Light, storm.Intensity);
        Assert.Equal(WeatherDescriptor.Thunderstorm, storm.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(storm.Types));
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(3500, metar.Clouds[0].HeightFeet);
        Assert.Equal(CloudType.Cumulonimbus, metar.Clouds[1].Type);
        Assert.Equal(4000, metar.Clouds[1].HeightFeet);
        Assert.Equal(9000, metar.Clouds[2].HeightFeet);
        Assert.Equal(11, metar.Temperature);
        Assert.Equal(10, metar.DewPoint);

        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(200, trend.Conditions!.Wind!.Direction);
        Assert.Equal(new Speed(10, SpeedUnit.Knots), trend.Conditions.Wind.Speed);
        Assert.Equal(350, trend.Conditions.Visibility!.Meters);
        WeatherPhenomenon trendStorm = Assert.Single(trend.Conditions.Weather);
        Assert.Equal(WeatherDescriptor.Thunderstorm, trendStorm.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(trendStorm.Types));
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 500 m is under 1 SM
    }
}
