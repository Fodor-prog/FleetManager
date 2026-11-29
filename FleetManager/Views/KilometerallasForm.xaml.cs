using FleetManager.Data;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Windows;

namespace FleetManager.Views
{
    public partial class KilometerallasForm : Window
    {
        private readonly int? szerkesztettKilometerId;
        private readonly int? eredetiGepjarmuId;

        public KilometerallasForm()
        {
            InitializeComponent();

            Loaded += KilometerallasForm_Loaded;

            btnMentes.Click += BtnMentes_Click;
            btnMegse.Click += BtnMegse_Click;

            btnMentes.IsEnabled = false;
        }

        public KilometerallasForm(Kilometerallas kilometerallas) : this()
        {
            szerkesztettKilometerId = kilometerallas.KilometerID;
            eredetiGepjarmuId = kilometerallas.GepjarmuID;

            Title = "FleetManager - Kilométeróra-bejegyzés szerkesztése";

            dpDatum.SelectedDate = kilometerallas.Datum;
            txtKilometer.Text = kilometerallas.Kilometer.ToString();
        }

        private async void KilometerallasForm_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (!szerkesztettKilometerId.HasValue)
            {
                dpDatum.SelectedDate = DateTime.Today;
            }

            try
            {
                await using var db = new FleetManagerDbContext();

                var gepjarmuvek = await db.Gepjarmuvek
                    .AsNoTracking()
                    .OrderBy(g => g.Rendszam)
                    .ToListAsync();

                cmbGepjarmu.ItemsSource = gepjarmuvek;

                if (gepjarmuvek.Count == 0)
                {
                    MessageBox.Show(
                        "Az adatbázisban nincs gépjármű.",
                        "FleetManager – Nincs gépjármű",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                if (eredetiGepjarmuId.HasValue)
                {
                    cmbGepjarmu.SelectedValue = eredetiGepjarmuId.Value;
                }

                btnMentes.IsEnabled = true;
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

        private async void BtnMentes_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (cmbGepjarmu.SelectedItem is not Gepjarmu kivalasztottGepjarmu)
            {
                MessageBox.Show(
                    "Válassz ki egy gépjárművet!",
                    "Hiányzó adat",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!dpDatum.SelectedDate.HasValue)
            {
                MessageBox.Show(
                    "Add meg a rögzítés dátumát!",
                    "Hiányzó adat",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            DateTime datum = dpDatum.SelectedDate.Value.Date;

            if (datum > DateTime.Today)
            {
                MessageBox.Show(
                    "A kilométeróra-bejegyzés dátuma nem lehet jövőbeli.",
                    "Hibás dátum",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!int.TryParse(
                    txtKilometer.Text.Trim(),
                    out int kilometer) ||
                kilometer < 0)
            {
                MessageBox.Show(
                    "A kilométeróra-állásnak nem negatív egész számnak kell lennie!",
                    "Hibás kilométeróra-állás",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                btnMentes.IsEnabled = false;

                await using var db = new FleetManagerDbContext();

                bool letezikGepjarmu = await db.Gepjarmuvek
                    .AnyAsync(g => g.GepjarmuID == kivalasztottGepjarmu.GepjarmuID);

                if (!letezikGepjarmu)
                {
                    MessageBox.Show(
                        "A kiválasztott gépjármű már nem található az adatbázisban.",
                        "FleetManager – Hiba",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                Kilometerallas kilometerallas;

                if (szerkesztettKilometerId.HasValue)
                {
                    Kilometerallas? meglevoKilometerallas =
                        await db.Kilometerallasok
                            .FindAsync(szerkesztettKilometerId.Value);

                    if (meglevoKilometerallas == null)
                    {
                        MessageBox.Show(
                            "A szerkesztendő kilométeróra-bejegyzés már nem található az adatbázisban.",
                            "FleetManager – Hiba",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    kilometerallas = meglevoKilometerallas;
                }
                else
                {
                    kilometerallas = new Kilometerallas();
                    db.Kilometerallasok.Add(kilometerallas);
                }

                kilometerallas.GepjarmuID = kivalasztottGepjarmu.GepjarmuID;
                kilometerallas.Datum = datum;
                kilometerallas.Kilometer = kilometer;

                await db.SaveChangesAsync();

                MessageBox.Show(
                    szerkesztettKilometerId.HasValue
                        ? "A kilométeróra-bejegyzés módosítása sikeres!"
                        : "A kilométeróra-állás sikeresen elmentve!",
                    "FleetManager – Sikeres mentés",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (DbUpdateException ex)
            {
                MessageBox.Show(
                    $"Nem sikerült elmenteni a kilométeróra-bejegyzést az adatbázisba.\n\n{ex.GetBaseException().Message}",
                    "FleetManager – Adatbázishiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Nem sikerült elmenteni a kilométeróra-bejegyzést.\n\n{ex.Message}",
                    "FleetManager – Mentési hiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                btnMentes.IsEnabled = true;
            }
        }

        private void BtnMegse_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}