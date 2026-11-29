using FleetManager.Data;
using FleetManager.Models;
using FleetManager.Views;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace FleetManager
{
    public partial class MainWindow : Window
    {
        private List<Gepjarmu> gepjarmuvek = new();
        private List<OsszesitettAdat> osszesitettAdatok = new();

        private class OsszesitettAdat
        {
            public string Adattipus { get; set; } = string.Empty;
            public string Azonosito { get; set; } = string.Empty;
            public string Kapcsolat { get; set; } = string.Empty;
            public string Reszletek { get; set; } = string.Empty;
        }

        public MainWindow()
        {
            InitializeComponent();

            Loaded += MainWindow_Loaded;

            btnUjGepjarmu.Click += BtnUjGepjarmu_Click;
            btnGepjarmuSzerkesztes.Click += BtnGepjarmuSzerkesztes_Click;
            btnGepjarmuTorles.Click += BtnGepjarmuTorles_Click;

            btnAttekintes.Click += BtnAttekintes_Click;
            btnGepjarmuvekMenu.Click += BtnGepjarmuvekMenu_Click;
            btnMunkavallalokMenu.Click += BtnMunkavallalokMenu_Click;
            btnSzervizelesekMenu.Click += BtnSzervizelesekMenu_Click;
            btnKilometerallasokMenu.Click += BtnKilometerallasokMenu_Click;

            txtGepjarmuKereses.TextChanged += TxtGepjarmuKereses_TextChanged;
            txtOsszesitettKereses.TextChanged += TxtOsszesitettKereses_TextChanged;

            pnlAttekintes.Visibility = Visibility.Collapsed;
            pnlKezdolap.Visibility = Visibility.Visible;
        }

        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            await GepjarmuvekBetolteseAsync();
            await DashboardFrissiteseAsync();
            await OsszesitettAdatokBetolteseAsync();
        }

        private async void BtnAttekintes_Click(
            object sender,
            RoutedEventArgs e)
        {
            pnlAttekintes.Visibility = Visibility.Collapsed;
            munkavallalokView.Visibility = Visibility.Collapsed;
            szervizelesekView.Visibility = Visibility.Collapsed;
            kilometerallasokView.Visibility = Visibility.Collapsed;

            pnlKezdolap.Visibility = Visibility.Visible;

            await GepjarmuvekBetolteseAsync();
            await DashboardFrissiteseAsync();
            await OsszesitettAdatokBetolteseAsync();
        }

        private void BtnGepjarmuvekMenu_Click(
            object sender,
            RoutedEventArgs e)
        {
            GepjarmuvekNezetMegjelenitese();
        }

        private void BtnMunkavallalokMenu_Click(
            object sender,
            RoutedEventArgs e)
        {
            pnlKezdolap.Visibility = Visibility.Collapsed;
            pnlAttekintes.Visibility = Visibility.Collapsed;
            szervizelesekView.Visibility = Visibility.Collapsed;
            kilometerallasokView.Visibility = Visibility.Collapsed;

            munkavallalokView.Visibility = Visibility.Visible;
        }

        private void BtnSzervizelesekMenu_Click(
            object sender,
            RoutedEventArgs e)
        {
            pnlKezdolap.Visibility = Visibility.Collapsed;
            pnlAttekintes.Visibility = Visibility.Collapsed;
            munkavallalokView.Visibility = Visibility.Collapsed;
            kilometerallasokView.Visibility = Visibility.Collapsed;

            szervizelesekView.Visibility = Visibility.Visible;
        }

        private void BtnKilometerallasokMenu_Click(
            object sender,
            RoutedEventArgs e)
        {
            pnlKezdolap.Visibility = Visibility.Collapsed;
            pnlAttekintes.Visibility = Visibility.Collapsed;
            munkavallalokView.Visibility = Visibility.Collapsed;
            szervizelesekView.Visibility = Visibility.Collapsed;

            kilometerallasokView.Visibility = Visibility.Visible;
        }

        private void GepjarmuvekNezetMegjelenitese()
        {
            pnlKezdolap.Visibility = Visibility.Collapsed;
            munkavallalokView.Visibility = Visibility.Collapsed;
            szervizelesekView.Visibility = Visibility.Collapsed;
            kilometerallasokView.Visibility = Visibility.Collapsed;

            pnlAttekintes.Visibility = Visibility.Visible;
        }

        private async Task DashboardFrissiteseAsync()
        {
            try
            {
                await using var db = new FleetManagerDbContext();

                int gepjarmuvekSzama = await db.Gepjarmuvek.CountAsync();
                int munkavallalokSzama = await db.Munkavallalok.CountAsync();

                var kilometerAdatok = await db.Kilometerallasok
                    .AsNoTracking()
                    .Select(k => new
                    {
                        k.GepjarmuID,
                        k.Datum,
                        k.KilometerID,
                        k.Kilometer
                    })
                    .ToListAsync();

                long osszesMegtettKilometer = 0;

                var jarmuCsoportok = kilometerAdatok
                    .GroupBy(k => k.GepjarmuID);

                foreach (var jarmuCsoport in jarmuCsoportok)
                {
                    var rendezettAdatok = jarmuCsoport
                        .OrderBy(k => k.Datum)
                        .ThenBy(k => k.KilometerID)
                        .ToList();

                    if (rendezettAdatok.Count < 2)
                    {
                        continue;
                    }

                    long elsoKilometer = rendezettAdatok.First().Kilometer;
                    long utolsoKilometer = rendezettAdatok.Last().Kilometer;
                    long megtettKilometer = utolsoKilometer - elsoKilometer;

                    if (megtettKilometer > 0)
                    {
                        osszesMegtettKilometer += megtettKilometer;
                    }
                }

                txtDashboardGepjarmuvek.Text =
                    gepjarmuvekSzama.ToString("N0");

                txtDashboardMunkavallalok.Text =
                    munkavallalokSzama.ToString("N0");

                txtDashboardKilometer.Text =
                    $"{osszesMegtettKilometer:N0} km";
            }
            catch (Exception ex)
            {
                txtDashboardGepjarmuvek.Text = "–";
                txtDashboardMunkavallalok.Text = "–";
                txtDashboardKilometer.Text = "–";

                MessageBox.Show(
                    $"Nem sikerült betölteni a flottaáttekintés adatait.\n\n{ex.Message}",
                    "FleetManager – Adatbázishiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async Task OsszesitettAdatokBetolteseAsync()
        {
            try
            {
                await using var db = new FleetManagerDbContext();

                var munkavallalok = await db.Munkavallalok
                    .AsNoTracking()
                    .OrderBy(m => m.Nev)
                    .ToListAsync();

                var jarmuvek = await db.Gepjarmuvek
                    .Include(g => g.Munkavallalo)
                    .AsNoTracking()
                    .OrderBy(g => g.Rendszam)
                    .ToListAsync();

                var szervizelesek = await db.Szervizelesek
                    .Include(s => s.Gepjarmu)
                    .AsNoTracking()
                    .OrderByDescending(s => s.SzervizDatum)
                    .ToListAsync();

                var kilometerallasok = await db.Kilometerallasok
                    .Include(k => k.Gepjarmu)
                    .AsNoTracking()
                    .OrderByDescending(k => k.Datum)
                    .ToListAsync();

                var adatok = new List<OsszesitettAdat>();

                foreach (var munkavallalo in munkavallalok)
                {
                    adatok.Add(new OsszesitettAdat
                    {
                        Adattipus = "Munkavállaló",
                        Azonosito = munkavallalo.DolgozoID.ToString(),
                        Kapcsolat = "–",
                        Reszletek =
                            $"Név: {munkavallalo.Nev}\n" +
                            $"Részleg: {ErtekVagyKotojel(munkavallalo.Reszleg)}\n" +
                            $"E-mail: {ErtekVagyKotojel(munkavallalo.Email)}\n" +
                            $"Telefonszám: {ErtekVagyKotojel(munkavallalo.Telefonszam)}"
                    });
                }

                foreach (var gepjarmu in jarmuvek)
                {
                    adatok.Add(new OsszesitettAdat
                    {
                        Adattipus = "Gépjármű",
                        Azonosito = gepjarmu.GepjarmuID.ToString(),
                        Kapcsolat =
                            gepjarmu.Munkavallalo?.Nev
                            ?? "Nincs hozzárendelve",
                        Reszletek =
                            $"Rendszám: {gepjarmu.Rendszam}\n" +
                            $"Márka: {gepjarmu.Marka}\n" +
                            $"Modell: {gepjarmu.Modell}\n" +
                            $"Évjárat: {gepjarmu.Evjarat?.ToString() ?? "–"}\n" +
                            $"Alvázszám: {ErtekVagyKotojel(gepjarmu.Alvazszam)}\n" +
                            $"Üzemanyag: {ErtekVagyKotojel(gepjarmu.Uzemanyag)}\n" +
                            $"Kilométeróra: {gepjarmu.Kilometerora:N0} km\n" +
                            $"Műszaki lejárat: {DatumVagyKotojel(gepjarmu.MuszakiLejarat)}\n" +
                            $"Biztosítás lejárat: {DatumVagyKotojel(gepjarmu.BiztositasLejarat)}\n" +
                            $"Állapot: {gepjarmu.Allapot}\n" +
                            $"Dolgozóazonosító: {gepjarmu.DolgozoID?.ToString() ?? "–"}"
                    });
                }

                foreach (var szervizeles in szervizelesek)
                {
                    adatok.Add(new OsszesitettAdat
                    {
                        Adattipus = "Szervizelés",
                        Azonosito = szervizeles.SzervizID.ToString(),
                        Kapcsolat =
                            szervizeles.Gepjarmu?.Rendszam
                            ?? $"Gépjármű #{szervizeles.GepjarmuID}",
                        Reszletek =
                            $"Gépjármű-azonosító: {szervizeles.GepjarmuID}\n" +
                            $"Dátum: {szervizeles.SzervizDatum:yyyy.MM.dd}\n" +
                            $"Típus: {szervizeles.SzervizTipus}\n" +
                            $"Leírás: {ErtekVagyKotojel(szervizeles.Leiras)}\n" +
                            $"Költség: {szervizeles.Koltseg:N0} Ft\n" +
                            $"Kilométeróra: {(szervizeles.Kilometerora.HasValue ? $"{szervizeles.Kilometerora.Value:N0} km" : "–")}"
                    });
                }

                foreach (var kilometerallas in kilometerallasok)
                {
                    adatok.Add(new OsszesitettAdat
                    {
                        Adattipus = "Kilométeróra-állás",
                        Azonosito = kilometerallas.KilometerID.ToString(),
                        Kapcsolat =
                            kilometerallas.Gepjarmu?.Rendszam
                            ?? $"Gépjármű #{kilometerallas.GepjarmuID}",
                        Reszletek =
                            $"Gépjármű-azonosító: {kilometerallas.GepjarmuID}\n" +
                            $"Rögzítés dátuma: {kilometerallas.Datum:yyyy.MM.dd}\n" +
                            $"Kilométeróra-állás: {kilometerallas.Kilometer:N0} km"
                    });
                }

                osszesitettAdatok = adatok;

                OsszesitettAdatokSzurese();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Nem sikerült betölteni az összesített adatokat.\n\n{ex.Message}",
                    "FleetManager – Adatbázishiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private static string ErtekVagyKotojel(string? ertek)
        {
            return string.IsNullOrWhiteSpace(ertek)
                ? "–"
                : ertek;
        }

        private static string DatumVagyKotojel(DateTime? datum)
        {
            return datum.HasValue
                ? datum.Value.ToString("yyyy.MM.dd")
                : "–";
        }

        private void TxtOsszesitettKereses_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            OsszesitettAdatokSzurese();
        }

        private void OsszesitettAdatokSzurese()
        {
            string kereses = txtOsszesitettKereses.Text.Trim();

            if (string.IsNullOrWhiteSpace(kereses))
            {
                dgOsszesitettAdatok.ItemsSource = osszesitettAdatok;
                return;
            }

            var talalatok = osszesitettAdatok
                .Where(a =>
                    a.Adattipus.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    a.Azonosito.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    a.Kapcsolat.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    a.Reszletek.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            dgOsszesitettAdatok.ItemsSource = talalatok;
        }

        private async Task GepjarmuvekBetolteseAsync()
        {
            try
            {
                await using var db = new FleetManagerDbContext();

                gepjarmuvek = await db.Gepjarmuvek
                    .Include(g => g.Munkavallalo)
                    .AsNoTracking()
                    .OrderBy(g => g.Rendszam)
                    .ToListAsync();

                GepjarmuvekSzurese();
                StatisztikakFrissitese();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Nem sikerült betölteni a gépjárműveket.\n\n{ex.Message}",
                    "FleetManager – Adatbázishiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void TxtGepjarmuKereses_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            GepjarmuvekSzurese();
        }

        private void GepjarmuvekSzurese()
        {
            string kereses = txtGepjarmuKereses.Text.Trim();

            if (string.IsNullOrWhiteSpace(kereses))
            {
                dgGepjarmuvek.ItemsSource = gepjarmuvek;
                return;
            }

            var talalatok = gepjarmuvek
                .Where(g =>
                    g.Rendszam.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    g.Marka.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    g.Modell.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    (g.Evjarat?.ToString().Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ?? false) ||
                    g.Allapot.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    (g.Munkavallalo?.Nev.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ?? false))
                .ToList();

            dgGepjarmuvek.ItemsSource = talalatok;
        }

        private void StatisztikakFrissitese()
        {
            txtOsszesGepjarmu.Text =
                gepjarmuvek.Count.ToString();

            txtAktivGepjarmu.Text =
                gepjarmuvek.Count(g => g.Allapot == "Aktív").ToString();

            txtSzervizben.Text =
                gepjarmuvek.Count(g => g.Allapot == "Szervizben").ToString();

            DateTime harmincNapMulva = DateTime.Today.AddDays(30);

            txtLejaroMuszaki.Text =
                gepjarmuvek.Count(g =>
                    g.MuszakiLejarat.HasValue &&
                    g.MuszakiLejarat.Value.Date <= harmincNapMulva
                ).ToString();
        }

        private async void BtnUjGepjarmu_Click(
            object sender,
            RoutedEventArgs e)
        {
            var ablak = new GepjarmuForm
            {
                Owner = this
            };

            bool? sikeresMentes = ablak.ShowDialog();

            if (sikeresMentes == true)
            {
                await GepjarmuvekBetolteseAsync();
            }
        }

        private async void BtnGepjarmuSzerkesztes_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (dgGepjarmuvek.SelectedItem is not Gepjarmu kivalasztottGepjarmu)
            {
                MessageBox.Show(
                    "Először válassz ki egy gépjárművet a táblázatból!",
                    "FleetManager – Nincs kiválasztott gépjármű",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var ablak = new GepjarmuForm(kivalasztottGepjarmu)
            {
                Owner = this
            };

            bool? sikeresMentes = ablak.ShowDialog();

            if (sikeresMentes == true)
            {
                await GepjarmuvekBetolteseAsync();
            }
        }

        private async void BtnGepjarmuTorles_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (dgGepjarmuvek.SelectedItem is not Gepjarmu kivalasztottGepjarmu)
            {
                MessageBox.Show(
                    "Először válassz ki egy gépjárművet a táblázatból!",
                    "FleetManager – Nincs kiválasztott gépjármű",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MessageBoxResult valasz = MessageBox.Show(
                $"Biztosan törölni szeretnéd a(z) {kivalasztottGepjarmu.Rendszam} rendszámú gépjárművet?\n\n" +
                "A művelet nem vonható vissza!",
                "FleetManager – Gépjármű törlése",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (valasz != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                btnGepjarmuTorles.IsEnabled = false;

                await using var db = new FleetManagerDbContext();

                int gepjarmuId = kivalasztottGepjarmu.GepjarmuID;

                bool vanSzervizeles = await db.Szervizelesek
                    .AnyAsync(s => s.GepjarmuID == gepjarmuId);

                bool vanKilometerallas = await db.Kilometerallasok
                    .AnyAsync(k => k.GepjarmuID == gepjarmuId);

                if (vanSzervizeles || vanKilometerallas)
                {
                    MessageBox.Show(
                        "A gépjármű nem törölhető, mert szervizelési vagy kilométeróra-adatok kapcsolódnak hozzá.",
                        "FleetManager – Törlés nem engedélyezett",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                Gepjarmu? gepjarmu = await db.Gepjarmuvek
                    .FindAsync(gepjarmuId);

                if (gepjarmu == null)
                {
                    MessageBox.Show(
                        "A kiválasztott gépjármű már nem található az adatbázisban.",
                        "FleetManager – Hiba",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    await GepjarmuvekBetolteseAsync();
                    return;
                }

                db.Gepjarmuvek.Remove(gepjarmu);

                await db.SaveChangesAsync();

                MessageBox.Show(
                    "A gépjármű sikeresen törölve!",
                    "FleetManager – Sikeres törlés",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await GepjarmuvekBetolteseAsync();
            }
            catch (DbUpdateException)
            {
                MessageBox.Show(
                    "A gépjármű törlése nem sikerült. Lehetséges, hogy más adatbázisrekordok kapcsolódnak hozzá.",
                    "FleetManager – Törlési hiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Nem sikerült törölni a gépjárművet.\n\n{ex.Message}",
                    "FleetManager – Törlési hiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                btnGepjarmuTorles.IsEnabled = true;
            }
        }
    }
}