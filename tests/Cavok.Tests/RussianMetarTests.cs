namespace Cavok.Tests;

// Russian stations. Moscow (Domodedovo UUDD, Sheremetyevo UUEE) and Voronezh (UUOO) are live
// reports from aviationweather.gov on 2026-12-07; the rest (Murmansk ULMM, Salekhard USDD, Surgut
// USRR, Vnukovo UUWW, Samara UWWW and the dated Moscow reports) come from the Iowa State Mesonet
// archive, with the date in each test's comment. The Russian
// practice under test: winds in metres per second, the minimum visibility with a direction
// (2900 1200S), both a genuine RVR and a 6-digit runway-state code on the same designator
// (R31L/P2000D for the visual range, R31L/590330 for the runway contamination), and, at many
// regional stations but not the Moscow airports, the QFE in millimetres of mercury inside the
// remarks (QNH772 QFE758/1011).
public class RussianMetarTests
{
    [Fact]
    public void DomodedovoRvrAndRunwayStateOnTheSameRunway()
    {
        Metar metar = Metar.Parse("SPECI UUDD 070048Z 23004MPS 2900 1200S R31L/P2000D SN FEW007 OVC032 M03/M04 Q1021 R31L/590330 TEMPO 1200 SN");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(ReportType.Speci, metar.Type);
        Assert.Equal("UUDD", metar.Station);
        Assert.Equal(230, metar.Wind!.Direction);
        Assert.Equal(new Speed(4, SpeedUnit.MetersPerSecond), metar.Wind.Speed);
        Assert.Equal(2900, metar.Visibility!.Meters);
        Assert.Equal(1200, metar.Visibility.Minimum!.Meters);
        Assert.Equal(CompassDirection.South, metar.Visibility.Minimum.Direction);

        // Same designator twice: once as a visual range, once as a runway-state code.
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("31L", rvr.Runway);
        Assert.Equal(RvrQualifier.Above, rvr.Qualifier);
        Assert.Equal(2000, rvr.Value);
        Assert.Equal(RvrTendency.Down, rvr.Tendency);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal("31L", state.Runway);
        Assert.Equal(5, state.Deposit);
        Assert.Equal(9, state.Extent);
        Assert.Equal(3, state.Depth);
        Assert.Equal(30, state.Friction);
        Assert.Equal("R31L/590330", state.RawGroup);

        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(metar.Weather).Types));
        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(1200, trend.Conditions!.Visibility!.Meters);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 2,900 m, 700 ft few layer is no ceiling
    }

    [Fact]
    public void SheremetyevoRunwayStateAfterPressure()
    {
        Metar metar = Metar.Parse("METAR UUEE 070100Z 25005MPS 4300 -SN SCT009 OVC041 M03/M04 Q1020 R24C/590335 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal("UUEE", metar.Station);
        Assert.Equal(250, metar.Wind!.Direction);
        Assert.Equal(new Speed(5, SpeedUnit.MetersPerSecond), metar.Wind.Speed);
        Assert.Equal(4300, metar.Visibility!.Meters);
        Assert.Equal(WeatherIntensity.Light, Assert.Single(metar.Weather).Intensity);
        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Empty(metar.RunwayVisualRanges); // R24C/590335 is a runway state, not a visual range
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal("24C", state.Runway);
        Assert.Equal(5, state.Deposit);
        Assert.Equal(9, state.Extent);
        Assert.Equal(3, state.Depth);
        Assert.Equal(35, state.Friction);
        Assert.Equal(2, metar.Clouds.Count);
        Assert.Equal(4100, metar.Clouds[1].HeightFeet);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 4,300 m is under 3 SM; the ceiling is 4,100 ft
    }

    [Fact]
    public void MurmanskSleetShowerOfRainAndSnow()
    {
        // Murmansk, 22 November: -SHRASN, a sleet shower. One phenomenon group carrying TWO types in
        // reported order (rain, then snow), above-freezing temperatures, and a slush-contaminated runway.
        Metar metar = Metar.Parse("METAR ULMM 221900Z 33004MPS 9999 -SHRASN BKN012CB 01/01 Q1011 R31/690140 NOSIG RMK QFE751");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal("ULMM", metar.Station);
        Assert.Equal(330, metar.Wind!.Direction);
        Assert.Equal(new Speed(4, SpeedUnit.MetersPerSecond), metar.Wind.Speed);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        WeatherPhenomenon sleet = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.Light, sleet.Intensity);
        Assert.Equal(WeatherDescriptor.Showers, sleet.Descriptor);
        Assert.Equal(new[] { WeatherType.Rain, WeatherType.Snow }, sleet.Types);
        CloudLayer cb = metar.Clouds[0];
        Assert.Equal(CloudCover.Broken, cb.Cover);
        Assert.Equal(1200, cb.HeightFeet);
        Assert.Equal(CloudType.Cumulonimbus, cb.Type);
        Assert.Equal(1, metar.Temperature);
        Assert.Equal(1, metar.DewPoint);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal(6, state.Deposit); // slush on the runway
        Assert.Equal(9, state.Extent);
        Assert.Equal(1, state.Depth);
        Assert.Equal(40, state.Friction);
        Assert.Equal("QFE751", metar.Remarks);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 1,200 ft cumulonimbus ceiling
    }

    [Fact]
    public void MurmanskPartialFogWithRvrMinVisibilityAndFreezingFogTrend()
    {
        // Arctic Murmansk morning, 22 November: 1,700 m with the minimum 650 m to the southeast,
        // an RVR on the same runway as the runway-state group, partial fog under an OVC001
        // ceiling, and a freezing-fog trend. The Russian cloud-base remark (QBB030, a 30 m cloud
        // base) stays text.
        Metar metar = Metar.Parse("METAR ULMM 220800Z 16002MPS 1700 0650SE R31/0650U PRFG OVC001 M07/M08 Q1008 R31/690050 TEMPO 0700 FZFG RMK QBB030 OBST OBSC QFE749");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(160, metar.Wind!.Direction);
        Assert.Equal(new Speed(2, SpeedUnit.MetersPerSecond), metar.Wind.Speed);
        Assert.Equal(1700, metar.Visibility!.Meters);
        Assert.Equal(650, metar.Visibility.Minimum!.Meters);
        Assert.Equal(CompassDirection.SouthEast, metar.Visibility.Minimum.Direction);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("31", rvr.Runway);
        Assert.Equal(650, rvr.Value);
        Assert.Equal(RvrTendency.Up, rvr.Tendency);
        WeatherPhenomenon partialFog = Assert.Single(metar.Weather);
        Assert.Equal(WeatherDescriptor.Partial, partialFog.Descriptor);
        Assert.Equal(WeatherType.Fog, Assert.Single(partialFog.Types));
        CloudLayer ceiling = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Overcast, ceiling.Cover);
        Assert.Equal(100, ceiling.HeightFeet); // OVC001: a 100 ft ceiling
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal(6, state.Deposit);
        Assert.Equal(50, state.Friction);
        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(700, trend.Conditions!.Visibility!.Meters);
        Assert.Equal(WeatherDescriptor.Freezing, Assert.Single(trend.Conditions.Weather).Descriptor);
        Assert.Equal("QBB030 OBST OBSC QFE749", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 100 ft ceiling, 1,700 m
    }

    [Fact]
    public void VoronezhCavokWithRunwayStateSlashesAndQfeRemarks()
    {
        // Voronezh: CAVOK, a runway-state group that is entirely slashes (R30///////: no state
        // reported), and the Russian remarks with QNH and QFE in millimetres of mercury
        // (758 mmHg = 1011 hPa).
        Metar metar = Metar.Parse("METAR UUOO 070100Z 24004MPS CAVOK M13/M16 Q1030 R30/////// NOSIG RMK QNH772 QFE758/1011");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(240, metar.Wind!.Direction);
        Assert.True(metar.IsCavok);
        Assert.Null(metar.Visibility);
        Assert.Equal(-13, metar.Temperature);
        Assert.Equal(-16, metar.DewPoint);
        Assert.Equal(new Pressure(1030, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal("QNH772 QFE758/1011", metar.Remarks);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal("30", state.Runway);
        Assert.Null(state.Deposit);
        Assert.Null(state.Friction);
        Assert.Empty(metar.RunwayVisualRanges);
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void SalekhardArcticDeepColdCavok()
    {
        // Salekhard, 13 January, just north of the Arctic Circle: -35 with an even colder dew
        // point, CAVOK in a massive high (Q1039), a dry-snow runway state, and QFE in mmHg in the
        // remarks.
        Metar metar = Metar.Parse("METAR USDD 130100Z 25003MPS CAVOK M35/M38 Q1039 R04/450259 NOSIG RMK QFE773/1031");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(250, metar.Wind!.Direction);
        Assert.True(metar.IsCavok);
        Assert.Equal(-35, metar.Temperature);
        Assert.Equal(-38, metar.DewPoint); // 3-degree spread at 38 below zero
        Assert.Equal(new Pressure(1039, PressureUnit.Hectopascals), metar.Pressure);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal("04", state.Runway);
        Assert.Equal(4, state.Deposit); // dry snow
        Assert.Equal(5, state.Extent);
        Assert.Equal(2, state.Depth);
        Assert.Equal(59, state.Friction);
        Assert.Equal("QFE773/1031", metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void SurgutDeepColdWithPartialSlashRunwayState()
    {
        // Surgut, 13 January: -37 with a -40 dew point. The runway state R25/32//55 carries
        // slashes inside the digit body: the depth field is missing while deposit, extent and
        // friction are known.
        Metar metar = Metar.Parse("METAR USRR 131600Z 28004MPS CAVOK M37/M40 Q1044 R25/32//55 RMK QFE778");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(280, metar.Wind!.Direction);
        Assert.True(metar.IsCavok);
        Assert.Equal(-37, metar.Temperature);
        Assert.Equal(-40, metar.DewPoint);
        Assert.Equal(new Pressure(1044, PressureUnit.Hectopascals), metar.Pressure);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal("25", state.Runway);
        Assert.Equal(3, state.Deposit);
        Assert.Equal(2, state.Extent);
        Assert.Null(state.Depth); // //: the depth is missing, never zero
        Assert.Equal(55, state.Friction);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void SalekhardTotalSensorOutageStillSaysCavok()
    {
        // Salekhard, 16 April: every sensor is out, so the wind, temperature, dew point and
        // pressure are all slashes, yet the report still says CAVOK. Nothing is zero, nothing
        // throws, and the QFE remark keeps its slashes as text.
        Metar metar = Metar.Parse("METAR USDD 162000Z /////MPS CAVOK ///// Q//// NOSIG RMK QFE////////");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.Wind!.IsMissing);
        Assert.Null(metar.Wind.Direction);
        Assert.Null(metar.Wind.Speed);
        Assert.True(metar.IsCavok);
        Assert.Null(metar.Temperature);
        Assert.Null(metar.DewPoint);
        Assert.Null(metar.Pressure);
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal("QFE////////", metar.Remarks);
    }

    [Fact]
    public void DomodedovoRunwayNotOperationalBesideVisualRange()
    {
        // Domodedovo, 2 January: the runway-state group R13R///99// reports only a depth of 99
        // (runway not operational); deposit, extent and friction are all slashes. The same
        // designator also carries a visual range, R13R/P2000D.
        Metar metar = Metar.Parse("METAR UUDD 022230Z 14005MPS 1700 1200SW R13R/P2000D SN OVC022 M08/M09 Q0997 R13R///99// TEMPO 1000 SN");

        Assert.Empty(metar.Diagnostics);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("13R", rvr.Runway);
        Assert.Equal(RvrQualifier.Above, rvr.Qualifier);
        Assert.Equal(2000, rvr.Value);
        Assert.Equal(RvrTendency.Down, rvr.Tendency);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal("13R", state.Runway);
        Assert.Null(state.Deposit);
        Assert.Null(state.Extent);
        Assert.Equal(99, state.Depth);
        Assert.Null(state.Friction);
        Assert.False(state.Cleared);
        Assert.Equal(1700, metar.Visibility!.Meters);
        Assert.Equal(1200, metar.Visibility.Minimum!.Meters);
        Assert.Equal(CompassDirection.SouthWest, metar.Visibility.Minimum.Direction);
        Assert.Equal(1000, Assert.Single(metar.Trends).Conditions!.Visibility!.Meters);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 1,700 m is above 1 SM, below 3 SM; the OVC022 ceiling is higher
    }

    [Fact]
    public void SurgutClearedRunwayWithoutFrictionAndWithFriction()
    {
        // Surgut, 4 March: R07/CLRD// says the contamination is cleared and the friction is
        // not reported. It must not become a friction of zero. (A Samara report from 22 August
        // carries R33/CLRD63, the same state with a friction of 63.)
        Metar metar = Metar.Parse("METAR USRR 041100Z 09005MPS CAVOK M21/M26 Q1019 R07/CLRD// RMK OBST OBSC QFE759");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(90, metar.Wind!.Direction);
        Assert.True(metar.IsCavok);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal("07", state.Runway);
        Assert.True(state.Cleared);
        Assert.Null(state.Deposit);
        Assert.Null(state.Friction);
        Assert.Equal("R07/CLRD//", state.RawGroup);
        Assert.Equal("OBST OBSC QFE759", metar.Remarks);

        Metar withFriction = Metar.Parse("METAR UWWW 220800Z 30006MPS 9999 SCT033 23/13 Q1014 R33/CLRD63 NOSIG RMK R23 //////MPS R05 //////MPS R33 /31004MPS QNH760 R33 /QFE750/1000");

        Assert.Empty(withFriction.Diagnostics);
        RunwayState clearedWithFriction = Assert.Single(withFriction.RunwayStates);
        Assert.True(clearedWithFriction.Cleared);
        Assert.Equal(63, clearedWithFriction.Friction);
        Assert.Equal("R23 //////MPS R05 //////MPS R33 /31004MPS QNH760 R33 /QFE750/1000", withFriction.Remarks);
    }

    [Fact]
    public void SheremetyevoRecentSnowAndWindShearOnTwoRunways()
    {
        // Sheremetyevo, 7 January: RESN (recent snow) and two separate WS groups, one for each
        // parallel runway, before the runway states.
        Metar metar = Metar.Parse("METAR UUEE 071030Z 09004MPS 5000 -SN FEW010 M05/M07 Q1013 RESN WS R06R WS R06C R06R/490326 R06C/490326 TEMPO 1100 SN");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(metar.RecentWeather).Types));
        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(metar.Weather).Types)); // present weather is separate
        Assert.Equal(2, metar.WindShear.Count);
        Assert.Equal("06R", metar.WindShear[0].Runway);
        Assert.Equal("06C", metar.WindShear[1].Runway);
        Assert.All(metar.WindShear, shear => Assert.False(shear.AllRunways));
        Assert.Equal(2, metar.RunwayStates.Count);
        Assert.Equal("06R", metar.RunwayStates[0].Runway);
        Assert.Equal("06C", metar.RunwayStates[1].Runway);
        Assert.Equal(1100, Assert.Single(metar.Trends).Conditions!.Visibility!.Meters);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 5,000 m is above 3 SM, below 5 SM
    }

    [Fact]
    public void VnukovoBecomingFromATimeOfDay()
    {
        // Vnukovo, 2 January: BECMG FM0930 2000 SN is a becoming trend with a start time, and the
        // report body says NSC.
        Metar metar = Metar.Parse("METAR UUWW 020830Z 14007MPS 9999 -SN NSC M12/M14 Q1004 R19/420342 BECMG FM0930 2000 SN");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(CloudCondition.NoSignificantCloud, metar.CloudCondition);
        Assert.Empty(metar.Clouds);
        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Becoming, trend.Kind);
        Assert.Equal(new TimeOfDay(9, 30), trend.From);
        Assert.Null(trend.Until);
        Assert.Equal(2000, trend.Conditions!.Visibility!.Meters);
        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(trend.Conditions.Weather).Types));
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // the trend does not change the current category
    }

    [Fact]
    public void SalekhardArcticIceFogWithVariableWind()
    {
        // Salekhard freezing fog at its worst, 22 November: 100 m visibility, the 50 m minimum to
        // the northeast, a decreasing RVR on the same runway as the runway-state group, VV001, and
        // a variable 1 m/s wind. The QBB050 remark (a 50 m cloud base) stays text.
        Metar metar = Metar.Parse("METAR USDD 221400Z VRB01MPS 0100 0050NE R04/0450D FZFG VV001 M13/M14 Q1010 R04/610155 NOSIG RMK QBB050");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.Wind!.IsVariable);
        Assert.Null(metar.Wind.Direction);
        Assert.Equal(new Speed(1, SpeedUnit.MetersPerSecond), metar.Wind.Speed);
        Assert.Equal(100, metar.Visibility!.Meters);
        Assert.Equal(50, metar.Visibility.Minimum!.Meters);
        Assert.Equal(CompassDirection.NorthEast, metar.Visibility.Minimum.Direction);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal(450, rvr.Value);
        Assert.Equal(RvrTendency.Down, rvr.Tendency);
        WeatherPhenomenon freezingFog = Assert.Single(metar.Weather);
        Assert.Equal(WeatherDescriptor.Freezing, freezingFog.Descriptor);
        Assert.Equal(WeatherType.Fog, Assert.Single(freezingFog.Types));
        CloudLayer vv = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.VerticalVisibility, vv.Cover);
        Assert.Equal(100, vv.HeightFeet);
        RunwayState state = Assert.Single(metar.RunwayStates);
        Assert.Equal(6, state.Deposit);
        Assert.Equal(55, state.Friction);
        Assert.Equal("QBB050", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 100 m in freezing fog
    }
}
