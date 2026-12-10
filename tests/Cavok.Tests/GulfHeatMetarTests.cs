namespace Cavok.Tests;

// Gulf heat, 2026: Dubai and Doha above 40 degrees with desert-heat spreads (Doha
// 46/04 is a 42-degree spread), plus the dust events at Al Maktoum (OMDW) and the haze at Ali
// Al Salem (OKAS), the USAF base in Kuwait, which mixes a metric visibility with US conventions.
public class GulfHeatMetarTests
{
    [Fact]
    public void DohaFortySixDegreesCavok()
    {
        Metar metar = Metar.Parse("METAR OTBD 051000Z 31009KT 280V340 CAVOK 46/04 Q0997 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(310, metar.Wind!.Direction);
        Assert.Equal(280, metar.Wind.VariableFrom);
        Assert.Equal(340, metar.Wind.VariableTo);
        Assert.True(metar.IsCavok);
        Assert.Equal(46, metar.Temperature);
        Assert.Equal(4, metar.DewPoint); // a 42-degree spread: no fog risk in sight
        Assert.Equal(new Pressure(997, PressureUnit.Hectopascals), metar.Pressure);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void DubaiHeatWithWindShearAllRunways()
    {
        Metar metar = Metar.Parse("METAR OMDB 030930Z 10007KT 040V130 6000 NSC 43/25 Q0999 WS ALL RWY BECMG 33012KT");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(100, metar.Wind!.Direction);
        Assert.Equal(new Speed(7, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(40, metar.Wind.VariableFrom);
        Assert.Equal(130, metar.Wind.VariableTo);
        Assert.Equal(6000, metar.Visibility!.Meters);
        Assert.Equal(CloudCondition.NoSignificantCloud, metar.CloudCondition);
        Assert.Equal(43, metar.Temperature);
        Assert.Equal(25, metar.DewPoint);
        WindShear shear = Assert.Single(metar.WindShear);
        Assert.True(shear.AllRunways); // WS ALL RWY: every runway, no single designator
        Assert.Null(shear.Runway);
        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Becoming, trend.Kind);
        Assert.Equal(330, trend.Conditions!.Wind!.Direction); // a trend carrying wind only
        Assert.Equal(new Speed(12, SpeedUnit.Knots), trend.Conditions.Wind.Speed);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 6,000 m is under 5 SM
    }

    [Fact]
    public void AlMaktoumDustTrendUnderCavok()
    {
        // CAVOK now, dust at times during the next two hours (TEMPO): the trend carries a
        // visibility and a dust type even though the current sky is clear.
        Metar metar = Metar.Parse("METAR OMDW 240900Z 34012KT CAVOK 38/12 Q1009 TEMPO 4000 DU");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsCavok);
        Assert.Equal(38, metar.Temperature);
        Trend trend = Assert.Single(metar.Trends);
        Assert.Equal(TrendKind.Temporary, trend.Kind);
        Assert.Equal(4000, trend.Conditions!.Visibility!.Meters);
        Assert.Equal(WeatherType.Dust, Assert.Single(Assert.Single(trend.Conditions.Weather).Types));
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // the trend does not demote the current state
    }

    [Fact]
    public void AlMaktoumDustWithDirectionalMinimumVisibility()
    {
        Metar metar = Metar.Parse("METAR OMDW 261030Z 33015KT 9000 4000NE DU NSC 35/14 Q1010 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(330, metar.Wind!.Direction);
        Assert.Equal(new Speed(15, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(9000, metar.Visibility!.Meters);
        Assert.Equal(4000, metar.Visibility.Minimum!.Meters); // the dust bank sits to the northeast
        Assert.Equal(CompassDirection.NorthEast, metar.Visibility.Minimum.Direction);
        Assert.Equal(WeatherType.Dust, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(CloudCondition.NoSignificantCloud, metar.CloudCondition);
        Assert.Equal(35, metar.Temperature);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory); // the prevailing 9,000 m decides; the 4,000 m NE minimum does not
    }

    [Fact]
    public void AliAlSalemUsafHazeWithMetricVisibilityAndInchesOfMercury()
    {
        // Ali Al Salem Air Base, Kuwait: a USAF station in the Gulf mixing a metric visibility
        // (8000) with US conventions (inHg, CLR, SLP remarks, $), with haze and a 31-degree
        // spread in desert air.
        Metar metar = Metar.Parse("METAR OKAS 051455Z AUTO 34015KT 8000 HZ CLR 37/06 A2970 RMK AO2 SLP052 T03650057 53015 $");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(340, metar.Wind!.Direction);
        Assert.Equal(new Speed(15, SpeedUnit.Knots), metar.Wind.Speed);
        Assert.Equal(8000, metar.Visibility!.Meters);
        Assert.Equal(WeatherType.Haze, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(CloudCondition.Clear, metar.CloudCondition);
        Assert.Equal(37, metar.Temperature);
        Assert.Equal(6, metar.DewPoint);
        Assert.Equal(29.70, metar.Pressure!.Value.Value, 2);
        Assert.Equal(PressureUnit.InchesOfMercury, metar.Pressure.Value.Unit);
        Assert.Equal("AO2 SLP052 T03650057 53015 $", metar.Remarks);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 8,000 m is still under 5 SM
    }
}
