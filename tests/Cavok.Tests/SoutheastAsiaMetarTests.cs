namespace Cavok.Tests;

// Southeast Asia: Bangkok's Suvarnabhumi (VTBS), Vientiane (VLVT) and Chiang Mai (VTCC). The
// first two tests are live reports from aviationweather.gov on 2026-12-07; the rest come from
// the Iowa State Mesonet archive, with the date in each test's comment. What sets the region
// apart: trends with only an end time (TEMPO TL1130) or both ends (BECMG FM0100 TL0130), one WS
// group per runway, burning-season smoke at Chiang Mai, and, at Vientiane, plain-language text
// after the pressure group.
public class SoutheastAsiaMetarTests
{
    [Fact]
    public void BangkokSuvarnabhumiHumidWithVariableWind()
    {
        Metar metar = Metar.Parse("METAR VTBS 070130Z 20004KT 170V230 9000 FEW017 29/26 Q1012 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(200, metar.Wind!.Direction);
        Assert.Equal(new Speed(4, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(170, metar.Wind.VariableFrom);
        Assert.Equal(230, metar.Wind.VariableTo);
        Assert.Equal(9000, metar.Visibility!.Meters);
        Assert.Equal(CloudCover.Few, Assert.Single(metar.Clouds).Cover);
        Assert.Equal(1700, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(26, metar.DewPoint); // near-saturated heat
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void VientianeHumidMorning()
    {
        // Wattay International, Vientiane: 7,000 m in humid morning air with a single high
        // scattered layer.
        Metar metar = Metar.Parse("METAR VLVT 070130Z 09002KT 7000 SCT200 24/20 Q1013 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(90, metar.Wind!.Direction);
        Assert.Equal(new Speed(2, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(7000, metar.Visibility!.Meters);
        CloudLayer layer = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Scattered, layer.Cover);
        Assert.Equal(20000, layer.HeightFeet);
        Assert.Equal(24, metar.Temperature);
        Assert.Equal(20, metar.DewPoint);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 7,000 m is under 5 SM
    }

    [Fact]
    public void SuvarnabhumiPreMonsoonBuildupWithLowCumulonimbus()
    {
        // Suvarnabhumi, 8 March, the pre-monsoon hot season: FEW020CB, a 34/20 spread, and the
        // wind swinging 040V180 from the northeast through east to south.
        Metar metar = Metar.Parse("METAR VTBS 080430Z 07008KT 040V180 9999 FEW020CB SCT030 34/20 Q1012 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(70, metar.Wind!.Direction);
        Assert.Equal(40, metar.Wind.VariableFrom);
        Assert.Equal(180, metar.Wind.VariableTo);
        CloudLayer cb = metar.Clouds[0];
        Assert.Equal(CloudCover.Few, cb.Cover);
        Assert.Equal(2000, cb.HeightFeet);
        Assert.Equal(CloudType.Cumulonimbus, cb.Type); // CB base at 2,000 ft: buildup season
        Assert.Equal(3000, metar.Clouds[1].HeightFeet);
        Assert.Equal(34, metar.Temperature);
        Assert.Equal(20, metar.DewPoint);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // few CB is no ceiling
    }

    [Fact]
    public void SuvarnabhumiTempoEndingAtATimeWithRecentRain()
    {
        // Suvarnabhumi, 8 February: RERA (recent rain), and TEMPO TL1130, a trend that has an
        // end time but no start: the thunderstorm is forecast until 11:30.
        Metar metar = Metar.Parse("METAR VTBS 081030Z 13012KT 110V170 8000 -RA FEW018CB SCT035 BKN070 29/23 Q1010 RERA TEMPO TL1130 3000 TSRA");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(130, metar.Wind!.Direction);
        Assert.Equal(new Speed(12, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(110, metar.Wind.VariableFrom);
        Assert.Equal(170, metar.Wind.VariableTo);
        Assert.Equal(8000, metar.Visibility!.Meters);
        WeatherPhenomenon rain = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.Light, rain.Intensity);
        Assert.Equal(WeatherType.Rain, Assert.Single(rain.Types));
        Assert.Equal(WeatherType.Rain, Assert.Single(Assert.Single(metar.RecentWeather).Types));
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(CloudType.Cumulonimbus, metar.Clouds[0].Type);
        Assert.Equal(1800, metar.Clouds[0].HeightFeet);
        Assert.Equal(7000, metar.Clouds[2].HeightFeet);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(23, metar.DewPoint);

        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Null(trend.From);
        Assert.Equal(new TimeOfDay(11, 30), trend.Until);
        Assert.Equal(3000, trend.Conditions!.Visibility!.Meters);
        WeatherPhenomenon storm = Assert.Single(trend.Conditions.Weather);
        Assert.Equal(WeatherDescriptor.Thunderstorm, storm.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(storm.Types));
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 8,000 m is under 5 SM; the ceiling is 7,000 ft
    }

    [Fact]
    public void SuvarnabhumiThunderstormWithFourWindShearGroups()
    {
        // Suvarnabhumi, 10 May: a thunderstorm with 21 kt wind, a minimum visibility of 1,500 m
        // to the north, and one WS group for each runway end: R01, R19, R02R and R20L.
        Metar metar = Metar.Parse("METAR VTBS 100900Z 03021KT 8000 1500N -TSRA FEW010 FEW020CB BKN030 30/22 Q1006 WS R01 WS R19 WS R02R WS R20L NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(30, metar.Wind!.Direction);
        Assert.Equal(new Speed(21, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(8000, metar.Visibility!.Meters);
        Assert.Equal(1500, metar.Visibility.Minimum!.Meters);
        Assert.Equal(CompassDirection.North, metar.Visibility.Minimum.Direction);
        WeatherPhenomenon storm = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.Light, storm.Intensity);
        Assert.Equal(WeatherDescriptor.Thunderstorm, storm.Descriptor);
        Assert.Equal(WeatherType.Rain, Assert.Single(storm.Types));
        Assert.Equal(new[] { "01", "19", "02R", "20L" }, metar.WindShear.Select(shear => shear.Runway));
        Assert.All(metar.WindShear, shear => Assert.False(shear.AllRunways));
        Assert.Equal(30, metar.Temperature);
        Assert.Equal(22, metar.DewPoint);
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 8,000 m; the BKN030 ceiling is also MVFR
    }

    [Fact]
    public void DonMueangFogWithRvrAndBecomingBetweenTwoTimes()
    {
        // Don Mueang, 17 January: 600 m in fog with a decreasing RVR and a 100 ft vertical
        // visibility, and BECMG FM0100 TL0130, a becoming trend with both a start and an end time.
        Metar metar = Metar.Parse("METAR VTBD 170030Z 12004KT 090V150 0600 R21/0500D FG VV001 23/23 Q1011 BECMG FM0100 TL0130 1000 BR");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(120, metar.Wind!.Direction);
        Assert.Equal(new Speed(4, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(600, metar.Visibility!.Meters);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("21", rvr.Runway);
        Assert.Equal(500, rvr.Value);
        Assert.Equal(RvrTendency.Down, rvr.Tendency);
        Assert.Equal(WeatherType.Fog, Assert.Single(Assert.Single(metar.Weather).Types));
        CloudLayer vv = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.VerticalVisibility, vv.Cover);
        Assert.Equal(100, vv.HeightFeet);
        Assert.Equal(23, metar.Temperature);
        Assert.Equal(23, metar.DewPoint); // saturated

        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Becoming, trend.Kind);
        Assert.Equal(new TimeOfDay(1, 0), trend.From);
        Assert.Equal(new TimeOfDay(1, 30), trend.Until);
        Assert.Equal(1000, trend.Conditions!.Visibility!.Meters);
        Assert.Equal(WeatherType.Mist, Assert.Single(Assert.Single(trend.Conditions.Weather).Types));
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 600 m, 100 ft vertical visibility
    }

    [Fact]
    public void ChiangMaiBurningSeasonSmoke()
    {
        // Chiang Mai, 6 March, the northern burning season: 3,000 m in smoke (FU), not fog or
        // haze, with a 29/18 temperature and dew point.
        Metar metar = Metar.Parse("METAR VTCC 060430Z 17006KT 140V220 3000 FU FEW035 29/18 Q1015 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(170, metar.Wind!.Direction);
        Assert.Equal(140, metar.Wind.VariableFrom);
        Assert.Equal(220, metar.Wind.VariableTo);
        Assert.Equal(3000, metar.Visibility!.Meters);
        Assert.Equal(WeatherType.Smoke, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(3500, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(18, metar.DewPoint);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 3,000 m is under 3 SM
    }

    [Fact]
    public void VientianeCbOverAdPlainLanguageIsAKnownParserGap()
    {
        // Vientiane, 25 February: the observer appends plain language, CB OVER AD
        // (cumulonimbus over the aerodrome), after the pressure group with no RMK marker. The
        // parser has no rule for it, so each word is an unknown group. About 100 Vientiane
        // reports carry it. The diagnostics pin that gap until the parser learns it; everything
        // else in the report, including the trend that follows, still parses.
        Metar metar = Metar.Parse("METAR VLVT 251200Z 22004KT 6000 TS FEW020 FEW030CB BKN050 29/24 Q1008 CB OVER AD NOSIG");

        Assert.Equal(new[] { "CB", "OVER", "AD" }, metar.Diagnostics.Select(diagnostic => diagnostic.Token));
        Assert.All(metar.Diagnostics, diagnostic => Assert.Equal(DiagnosticCode.UnknownGroup, diagnostic.Code));
        Assert.Equal(220, metar.Wind!.Direction);
        Assert.Equal(6000, metar.Visibility!.Meters);
        WeatherPhenomenon storm = Assert.Single(metar.Weather);
        Assert.Equal(WeatherDescriptor.Thunderstorm, storm.Descriptor);
        Assert.Empty(storm.Types);
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(CloudType.Cumulonimbus, metar.Clouds[1].Type);
        Assert.Equal(3000, metar.Clouds[1].HeightFeet);
        Assert.Equal(5000, metar.Clouds[2].HeightFeet);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(24, metar.DewPoint);
        Assert.Equal(new Pressure(1008, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 6,000 m is under 5 SM; the ceiling is 5,000 ft
    }
}
