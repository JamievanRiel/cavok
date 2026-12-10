namespace Cavok.Tests;

// The world extremes loop, live and archive reports from 2026. Kuwait at 51 degrees (the hottest
// report in the collection, 41-degree spread), Fairbanks at minus 20 under its winter inversion,
// Utqiagvik with its sensor-outage remark chain, Bethel at 1 SM with a feet-based RVR under
// VV020, Savoonga with a peak-wind and unknown-precipitation remark, Bergen (Europe's wettest
// city) in +RA at zero spread, Aswan in a desert winter, Singapore near-saturated, Diego Garcia
// with an estimated altimeter, and Williams Field in Antarctica with vicinity blowing snow and
// polar grid-wind remarks.
public class ExtremesMetarTests
{
    [Fact]
    public void KuwaitFiftyOneDegrees()
    {
        Metar metar = Metar.Parse("METAR OKKK 191100Z 02019KT CAVOK 51/10 Q0999 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsCavok);
        Assert.Equal(51, metar.Temperature);
        Assert.Equal(10, metar.DewPoint);
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void FairbanksWinterInversion()
    {
        // Fairbanks under the classic Alaska inversion: dead calm at minus 20, high layers only,
        // and no ice fog yet at 10 SM.
        Metar metar = Metar.Parse("METAR PAFA 070153Z 00000KT 10SM FEW100 SCT150 BKN200 M20/M23 A2942 RMK AO2 SLP979 T12001228 $");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.Wind!.IsCalm);
        Assert.Equal(10, metar.Visibility!.StatuteMiles);
        Assert.Equal(-20, metar.Temperature);
        Assert.Equal(-23, metar.DewPoint);
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(20000, metar.Clouds[2].HeightFeet);
        Assert.Equal(29.42, metar.Pressure!.Value.Value, 2);
        Assert.Equal("AO2 SLP979 T12001228 $", metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void UtqiagvikColdWithSensorOutageChain()
    {
        Metar metar = Metar.Parse("METAR PABR 070153Z AUTO 13004KT 3SM -SN BR OVC036 M16/M18 A2964 RMK AO2 SLP040 P0000 T11611183 TSNO CHINO NE VISNO NE $");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsAuto);
        Assert.Equal(3, metar.Visibility!.StatuteMiles);
        Assert.Equal(2, metar.Weather.Count);
        Assert.Equal(CloudCover.Overcast, Assert.Single(metar.Clouds).Cover);
        Assert.Equal(3600, Assert.Single(metar.Clouds).HeightFeet);
        Assert.Equal(-16, metar.Temperature);
        Assert.Equal(-18, metar.DewPoint);
        // The full sensor-outage chain stays remarks text: thunder, cloud height and visibility
        // sensors all flagged.
        Assert.Equal("AO2 SLP040 P0000 T11611183 TSNO CHINO NE VISNO NE $", metar.Remarks);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 3 SM exactly: the MVFR boundary
    }

    [Fact]
    public void BethelOneMileInSnowWithFeetRvrUnderVerticalVisibility()
    {
        // Western Alaska in snow: 1 SM, an RVR above 6,000 FEET, and VV020 for a 2,000 ft vertical
        // visibility in lieu of a ceiling.
        Metar metar = Metar.Parse("METAR PABE 070153Z 05008KT 1SM R19R/P6000FT -SN BR VV020 M03/M04 A2910 RMK AO2 SLP857 P0001 T10331044");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(1, metar.Visibility!.StatuteMiles);
        RunwayVisualRange rvr = Assert.Single(metar.RunwayVisualRanges);
        Assert.Equal("19R", rvr.Runway);
        Assert.Equal(RvrQualifier.Above, rvr.Qualifier);
        Assert.Equal(6000, rvr.Value);
        Assert.True(rvr.IsFeet); // feet-based RVR on a statute-mile report
        CloudLayer vv = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.VerticalVisibility, vv.Cover);
        Assert.Equal(2000, vv.HeightFeet); // VV020: 2,000 ft vertical visibility in lieu of a ceiling
        Assert.Equal(-3, metar.Temperature);
        Assert.Equal(-4, metar.DewPoint);
        Assert.Equal("AO2 SLP857 P0001 T10331044", metar.Remarks); // SLP, precipitation and tenths-temperature groups stay text
        Assert.Equal(FlightCategory.Ifr, metar.FlightCategory); // 1 SM is the IFR floor, not LIFR
    }

    [Fact]
    public void SavoongaPeakWindAndUnknownPrecipitationRemarks()
    {
        Metar metar = Metar.Parse("METAR PASA 070056Z AUTO 03021G32KT 8SM -SN OVC021 M05/M08 A2948 RMK AO2 PK WND 04034/0031 UPB07E32SNB2358E07B19E28B54 SLPNO P0000 T10501078 FZRANO");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(new Speed(21, SpeedUnit.Knots), metar.Wind!.Speed);
        Assert.Equal(new Speed(32, SpeedUnit.Knots), metar.Wind.Gust);
        Assert.Equal(8, metar.Visibility!.StatuteMiles);
        Assert.Equal(WeatherType.Snow, Assert.Single(Assert.Single(metar.Weather).Types));
        Assert.Equal(2100, Assert.Single(metar.Clouds).HeightFeet);
        // Peak wind, unknown precipitation (UP), no SLP, freezing-rain sensor off: all remarks text.
        Assert.Equal("AO2 PK WND 04034/0031 UPB07E32SNB2358E07B19E28B54 SLPNO P0000 T10501078 FZRANO", metar.Remarks);
        Assert.Equal(FlightCategory.Mvfr, metar.FlightCategory); // 2,100 ft ceiling, 8 SM
    }

    [Fact]
    public void BergenWettestCityHeavyRainAtZeroSpread()
    {
        // Bergen, Europe's wettest city: 2,500 m in +RA under VV003 with a zero-degree spread,
        // and the Norwegian tendency to report the wind aloft in the remarks.
        Metar metar = Metar.Parse("METAR ENBR 010420Z 15010KT 2500 +RA VV003 10/10 Q1026 RMK WIND 1200FT 21011KT");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(2500, metar.Visibility!.Meters);
        WeatherPhenomenon rain = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.Heavy, rain.Intensity);
        Assert.Equal(WeatherType.Rain, Assert.Single(rain.Types));
        CloudLayer vv = Assert.Single(metar.Clouds);
        Assert.Equal(CloudCover.VerticalVisibility, vv.Cover);
        Assert.Equal(300, vv.HeightFeet);
        Assert.Equal(10, metar.Temperature);
        Assert.Equal(10, metar.DewPoint); // zero spread: saturated in warm-sector rain
        Assert.Equal("WIND 1200FT 21011KT", metar.Remarks); // the 1,200 ft wind as remark text
        Assert.Equal(FlightCategory.Lifr, metar.FlightCategory);
    }

    [Fact]
    public void AswanDesertWinterCavok()
    {
        Metar metar = Metar.Parse("METAR HESN 070100Z 34005KT CAVOK 10/02 Q1020 NOSIG");

        Assert.Empty(metar.Diagnostics);
        Assert.True(metar.IsCavok);
        Assert.Equal(10, metar.Temperature);
        Assert.Equal(2, metar.DewPoint); // an 8-degree spread at only 10 degrees: desert winter
        Assert.Equal(TrendKind.NoSignificantChange, Assert.Single(metar.Trends).Kind);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void SingaporeNearSaturatedWithTcu()
    {
        Metar metar = Metar.Parse("METAR WSSL 070100Z 02004KT 320V050 9999 FEW018 FEW020TCU BKN300 29/27 Q1011");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(29, metar.Temperature);
        Assert.Equal(27, metar.DewPoint); // 29/27: the humid extreme
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(CloudType.ToweringCumulus, metar.Clouds[1].Type); // FEW020TCU
        Assert.Equal(2000, metar.Clouds[1].HeightFeet);
        Assert.Equal(30000, metar.Clouds[2].HeightFeet); // BKN300: a 30,000 ft ceiling
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void DiegoGarciaHumidWithEstimatedAltimeter()
    {
        Metar metar = Metar.Parse("METAR FJDG 070055Z 01008KT 9999 FEW020 SCT045 BKN090 26/24 A2982 RMK SLP098 ALSTG/SLP ESTMD P0001 T02560244");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(26, metar.Temperature);
        Assert.Equal(24, metar.DewPoint);
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(9000, metar.Clouds[2].HeightFeet);
        Assert.Equal(29.82, metar.Pressure!.Value.Value, 2);
        // The altimeter and SLP were estimated, not measured: remarks text says so.
        Assert.Equal("SLP098 ALSTG/SLP ESTMD P0001 T02560244", metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }

    [Fact]
    public void WilliamsFieldVicinityBlowingSnowWithPolarGridRemarks()
    {
        // Williams Field (Pegasus runway), McMurdo: blowing snow outside the station (VCBLSN),
        // and the polar convention of reporting the grid wind in the remarks, because magnetic
        // headings are meaningless near the pole.
        Metar metar = Metar.Parse("METAR NZWD 061655Z 14028KT 9999 VCBLSN FEW010 FEW030 BKN090 M06/M08 A2932 RMK AO2A VIS GRID SW-NW 2400 SLP913 WND DATA ESTMD ALSTG/SLP ESTMD GRID31028KT SDP/HDP HDN GRID NW");

        Assert.Empty(metar.Diagnostics);
        Assert.Equal(140, metar.Wind!.Direction);
        Assert.Equal(new Speed(28, SpeedUnit.Knots), metar.Wind.Speed);
        WeatherPhenomenon blowingSnow = Assert.Single(metar.Weather);
        Assert.Equal(WeatherIntensity.InVicinity, blowingSnow.Intensity); // VC: not at the station
        Assert.Equal(WeatherDescriptor.Blowing, blowingSnow.Descriptor);
        Assert.Equal(WeatherType.Snow, Assert.Single(blowingSnow.Types));
        Assert.Equal(3, metar.Clouds.Count);
        Assert.Equal(9000, metar.Clouds[2].HeightFeet);
        Assert.Equal(-6, metar.Temperature);
        Assert.Equal(-8, metar.DewPoint);
        // The polar grid wind and estimated-data remarks stay text.
        Assert.Equal("AO2A VIS GRID SW-NW 2400 SLP913 WND DATA ESTMD ALSTG/SLP ESTMD GRID31028KT SDP/HDP HDN GRID NW", metar.Remarks);
        Assert.Equal(FlightCategory.Vfr, metar.FlightCategory);
    }
}
