namespace Cavok.Tests;

// The big-wind tour: Kangerlussuaq (Greenland, 51 kt gusting 71 in snow), the Scottish islands
// in the 1 January gale, Reykjavik in an Iceland storm, and Kidlington. Reports from the Iowa
// State Mesonet archive, January 2026, plus three September 2026 storm reports from Marble Point,
// Antarctica.
public class BigWindMetarTests
{
    [Fact]
    public void KangerlussuaqGreenlandStormWithNotableParserGap()
    {
        // 51 kt gusting 71 in snow at 650 m with a 200 ft vertical visibility: the windiest
        // report outside Antarctica. NOTE: the real-world VV002/// (VV with the /// type suffix,
        // sent by Greenlandic automatic stations) is REJECTED by CloudParser, which accepts no
        // suffix after a VV group. The diagnostic pins that gap until the parser learns it.
        Metar metar = Metar.Parse("METAR BGKK 070420Z AUTO 08051G71KT 0650NDV -SN VV002/// M04/M11 Q1004");

        Assert.True(metar.IsAuto);
        Assert.Equal(80, metar.Wind!.Direction);
        Assert.Equal(new Speed(51, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(71, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(650, metar.Visibility!.Meters);
        Assert.True(metar.Visibility.NoDirectionalVariation); // NDV: no directional visibility variation
        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(-4, metar.Temperature);
        Assert.Equal(-11, metar.DewPoint);
        Assert.Empty(metar.Clouds); // the VV002/// group is rejected...
        Diagnostic diagnostic = Assert.Single(metar.Diagnostics); // ...and reported as a diagnostic
        Assert.Equal("VV002///", diagnostic.Token);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // 650 m still decides LIFR
    }

    [Fact]
    public void BenbeculaGaleWithLowCeiling()
    {
        Metar metar = Metar.Parse("METAR EGPL 011050Z AUTO 33029G50KT 9999 BKN010/// 06/01 Q1011");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(330, metar.Wind!.Direction);
        Assert.Equal(new Speed(29, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(50, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.True(metar.Visibility!.IsTenKmOrMore);
        CloudLayer ceiling = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Broken, ceiling.Cover);
        Assert.Equal(1000, ceiling.HeightFeet);
        Assert.True(ceiling.IsTypeNotObservable); // UK AUTO style: the /// type suffix
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 1,000 ft is exactly the MVFR line
    }

    [Fact]
    public void SumburghGaleInSnow()
    {
        Metar metar = Metar.Parse("METAR EGPB 011150Z AUTO 35030G48KT 4800 -SN SCT015/// BKN033/// 02/M02 Q0996");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(350, metar.Wind!.Direction);
        Assert.Equal(new Speed(30, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(48, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(4800, metar.Visibility!.Meters);
        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(2, metar.Clouds.Count);
        Assert.Equal(3300, metar.Clouds[1].HeightFeet);
        Assert.Equal(2, metar.Temperature);
        Assert.Equal(-2, metar.DewPoint);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 4,800 m misses 3 SM by 28 metres
    }

    [Fact]
    public void ReykjavikGaleWithBrokenCeiling()
    {
        Metar metar = Metar.Parse("METAR BIRK 180100Z 14027G48KT 9999 BKN017 07/03 Q0999");

        Assert.Empty(metar.Diagnostics);
        Assert.False(metar.IsAuto);
        Assert.Equal(140, metar.Wind!.Direction);
        Assert.Equal(new Speed(27, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(48, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(CloudCover.Broken, Assert.Single(metar.Clouds).Cover);
        Assert.Equal(1700, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(7, metar.Temperature);
        Assert.Equal(3, metar.DewPoint);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory);
    }

    [Fact]
    public void KidlingtonGaleWithRain()
    {
        Metar metar = Metar.Parse("METAR EGTK 112150Z 18021G35KT 9999 -RA SCT012 BKN021 10/09 Q0999");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(180, metar.Wind!.Direction);
        Assert.Equal(new Speed(21, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(35, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(WeatherType.Rain, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(2, metar.Clouds.Count);
        Assert.Equal(2100, metar.Clouds[1].HeightFeet);
        Assert.Equal(10, metar.Temperature);
        Assert.Equal(9, metar.DewPoint); // near-saturated gale
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory);
    }

    [Fact]
    public void MarblePointSeventyNineKnotGustInSquallAndBlowingSnow()
    {
        // Marble Point, Antarctica, 12 September: 55 kt gusting 79 with a squall (SQ) in blowing
        // snow and mist. 1,600 m is just under 1 SM, so visibility alone makes it LIFR.
        Metar metar = Metar.Parse("METAR NZCM 122209Z AUTO 20055G79KT 1600 BLSN BR SQ BKN021 OVC060 M11/M14 A2828 RMK AO2 PK WND 20079/2207 VIS 0600V3500 SLP583 T11131138");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(200, metar.Wind!.Direction);
        Assert.Equal(new Speed(55, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(79, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(1600, metar.Visibility!.Meters);
        Assert.Equal(3, metar.Weather.Count);
        Assert.Equal(WeatherDescriptor.Blowing, metar.Weather[0].Descriptor);
        Assert.Equal(WeatherType.Snow, Assert.Single(metar.Weather[0].Types));
        Assert.Equal(WeatherType.Mist, Assert.Single(metar.Weather[1].Types));
        Assert.Equal(WeatherType.Squalls, Assert.Single(metar.Weather[2].Types));
        Assert.Equal(2, metar.Clouds.Count);
        Assert.Equal(2100, metar.Clouds[0].HeightFeet);
        Assert.Equal(6000, metar.Clouds[1].HeightFeet);
        Assert.Equal(-11, metar.Temperature);
        Assert.Equal(-14, metar.DewPoint);
        Assert.Equal(28.28, metar.Pressure!.Value.Value, 2);
        // The peak wind and the variable visibility stay remarks text.
        Assert.Equal("AO2 PK WND 20079/2207 VIS 0600V3500 SLP583 T11131138", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void MarblePointPressureFallingRapidlyInSquall()
    {
        // Marble Point, 18 September: 59 kt gusting 74 at minus 18 with PRESFR (pressure falling
        // rapidly) and the trailing $ maintenance flag in the remarks. 1,900 m is IFR; the
        // 2,700 ft ceiling alone would only be MVFR.
        Metar metar = Metar.Parse("METAR NZCM 181939Z AUTO 20059G74KT 1900 BLSN BR SQ OVC027 M18/M21 A2855 RMK AO2 PK WND 19074/1938 PRESFR SLP673 T11801213 $");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(200, metar.Wind!.Direction);
        Assert.Equal(new Speed(59, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(74, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(1900, metar.Visibility!.Meters);
        Assert.Equal(3, metar.Weather.Count);
        Assert.Equal(WeatherType.Squalls, Assert.Single(metar.Weather[2].Types));
        CloudLayer ceiling = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Overcast, ceiling.Cover);
        Assert.Equal(2700, ceiling.HeightFeet);
        Assert.Equal(-18, metar.Temperature);
        Assert.Equal(-21, metar.DewPoint);
        Assert.Equal(28.55, metar.Pressure!.Value.Value, 2);
        // PK WND, PRESFR and the $ flag all stay remarks text.
        Assert.Equal("AO2 PK WND 19074/1938 PRESFR SLP673 T11801213 $", metar.Remarks);
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory);
    }

    [Fact]
    public void MarblePointSquallUnderOneHundredFootCeiling()
    {
        // Marble Point, 12 September, ninety minutes before the 79 kt gust: 59 kt gusting 73
        // under an OVC001 ceiling. 2,100 m is IFR on its own; the 100 ft ceiling makes it LIFR.
        Metar metar = Metar.Parse("METAR NZCM 122039Z AUTO 20059G73KT 2100 BLSN BR SQ OVC001 M12/M15 A2830 RMK AO2 PK WND 20073/2038 PRESFR SLP589 T11221146");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(200, metar.Wind!.Direction);
        Assert.Equal(new Speed(59, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(new Speed(73, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(2100, metar.Visibility!.Meters);
        Assert.Equal(3, metar.Weather.Count);
        Assert.Equal(WeatherType.Squalls, Assert.Single(metar.Weather[2].Types));
        CloudLayer ceiling = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.Overcast, ceiling.Cover);
        Assert.Equal(100, ceiling.HeightFeet);
        Assert.Equal(-12, metar.Temperature);
        Assert.Equal(-15, metar.DewPoint);
        Assert.Equal(28.30, metar.Pressure!.Value.Value, 2);
        Assert.Equal("AO2 PK WND 20073/2038 PRESFR SLP589 T11221146", metar.Remarks);
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory); // the ceiling decides
    }
}
