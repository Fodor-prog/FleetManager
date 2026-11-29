using FleetManager.Data;
using FleetManager.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace FleetManager.Views
{
    public partial class KilometerallasokView : UserControl
    {
        private List<Kilometerallas> kilometerallasok = new();

        public KilometerallasokView()
        {
            InitializeComponent();

            Loaded += KilometerallasokView_Loaded;

            txtKilometerKereses.TextChanged +=
                TxtKilometerKereses_TextChanged;

            btnUjKilometer.Click += BtnUjKilometer_Click;
            btnKilometerSzerkesztes.Click += BtnKilometerSzerkesztes_Click;
            btnKilometerTorles.Click += BtnKilometerTorles_Click;
        }

        private async void KilometerallasokView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            await KilometerallasokBetolteseAsync();
        }

        private async Task KilometerallasokBetolteseAsync()
        {
            try
            {
                await using var db = new FleetManagerDbContext();

                kilometerallasok = await db.Kilometerallasok
                    .Include(k => k.Gepjarmu)
                    .AsNoTracking()
                    .OrderByDescending(k => k.Datum)
                    .ThenByDescending(k => k.KilometerID)
                    .ToListAsync();

                KilometerallasokSzurese();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Nem sikerült betölteni a kilométeróra-állásokat.\n\n{ex.Message}",
                    "FleetManager – Adatbázishiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void TxtKilometerKereses_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            KilometerallasokSzurese();
        }

        private void KilometerallasokSzurese()
        {
            string kereses = txtKilometerKereses.Text.Trim();

            if (string.IsNullOrWhiteSpace(kereses))
            {
                dgKilometerallasok.ItemsSource = kilometerallasok;
                return;
            }

            var talalatok = kilometerallasok
                .Where(k =>
                    (k.Gepjarmu?.Rendszam.Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ?? false) ||
                    k.Kilometer.ToString().Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase) ||
                    k.Datum.ToString("yyyy.MM.dd").Contains(
                        kereses,
                        StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            dgKilometerallasok.ItemsSource = talalatok;
        }

        private async void BtnUjKilometer_Click(
            object sender,
            RoutedEventArgs e)
        {
            var ablak = new KilometerallasForm
            {
                Owner = Window.GetWindow(this)
            };

            bool? sikeresMentes = ablak.ShowDialog();

            if (sikeresMentes == true)
            {
                await KilometerallasokBetolteseAsync();
            }
        }

        private async void BtnKilometerSzerkesztes_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (dgKilometerallasok.SelectedItem is not Kilometerallas kivalasztottKilometerallas)
            {
                MessageBox.Show(
                    "Először válassz ki egy kilométeróra-bejegyzést a táblázatból!",
                    "FleetManager – Nincs kiválasztott bejegyzés",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var ablak = new KilometerallasForm(kivalasztottKilometerallas)
            {
                Owner = Window.GetWindow(this)
            };

            bool? sikeresMentes = ablak.ShowDialog();

            if (sikeresMentes == true)
            {
                await KilometerallasokBetolteseAsync();
            }
        }

        private async void BtnKilometerTorles_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (dgKilometerallasok.SelectedItem is not Kilometerallas kivalasztottKilometerallas)
            {
                MessageBox.Show(
                    "Először válassz ki egy kilométeróra-bejegyzést a táblázatból!",
                    "FleetManager – Nincs kiválasztott bejegyzés",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            string rendszam = kivalasztottKilometerallas.Gepjarmu?.Rendszam
                ?? "Ismeretlen rendszám";

            MessageBoxResult valasz = MessageBox.Show(
                $"Biztosan törölni szeretnéd ezt a kilométeróra-bejegyzést?\n\n" +
                $"Rendszám: {rendszam}\n" +
                $"Dátum: {kivalasztottKilometerallas.Datum:yyyy.MM.dd}\n" +
                $"Kilométeróra-állás: {kivalasztottKilometerallas.Kilometer:N0} km\n\n" +
                "A művelet nem vonható vissza!",
                "FleetManager – Kilométeróra-bejegyzés törlése",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (valasz != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                btnKilometerTorles.IsEnabled = false;

                await using var db = new FleetManagerDbContext();
                await using var tranzakcio =
                    await db.Database.BeginTransactionAsync();

                Kilometerallas? kilometerallas = await db.Kilometerallasok
                    .FindAsync(kivalasztottKilometerallas.KilometerID);

                if (kilometerallas == null)
                {
                    MessageBox.Show(
                        "A kiválasztott kilométeróra-bejegyzés már nem található az adatbázisban.",
                        "FleetManager – Hiba",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    await KilometerallasokBetolteseAsync();
                    return;
                }

                int gepjarmuId = kilometerallas.GepjarmuID;

                db.Kilometerallasok.Remove(kilometerallas);

                await db.SaveChangesAsync();

                var legutolsoBejegyzes = await db.Kilometerallasok
                    .AsNoTracking()
                    .Where(k => k.GepjarmuID == gepjarmuId)
                    .OrderByDescending(k => k.Datum)
                    .ThenByDescending(k => k.KilometerID)
                    .Select(k => new { k.Kilometer })
                    .FirstOrDefaultAsync();

                if (legutolsoBejegyzes != null)
                {
                    Gepjarmu? gepjarmu = await db.Gepjarmuvek
                        .FindAsync(gepjarmuId);

                    if (gepjarmu != null)
                    {
                        gepjarmu.Kilometerora = legutolsoBejegyzes.Kilometer;
                    }
                }

                await db.SaveChangesAsync();
                await tranzakcio.CommitAsync();

                MessageBox.Show(
                    "A kilométeróra-bejegyzés sikeresen törölve!" +
                    (legutolsoBejegyzes != null
                        ? "\nA gépjármű aktuális kilométeróra-állása is frissült."
                        : "\nNem maradt kilométeróra-előzmény, ezért a gépjármű korábbi aktuális értékét megtartottuk."),
                    "FleetManager – Sikeres törlés",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await KilometerallasokBetolteseAsync();
            }
            catch (DbUpdateException ex)
            {
                MessageBox.Show(
                    $"Nem sikerült törölni a kilométeróra-bejegyzést az adatbázisból.\n\n{ex.GetBaseException().Message}",
                    "FleetManager – Törlési hiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Nem sikerült törölni a kilométeróra-bejegyzést.\n\n{ex.Message}",
                    "FleetManager – Törlési hiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                btnKilometerTorles.IsEnabled = true;
            }
        }
    }
}