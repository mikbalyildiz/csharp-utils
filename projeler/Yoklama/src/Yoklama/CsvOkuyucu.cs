using System.Globalization;

namespace Yoklama;

/// <summary>
/// Reads a student list. Accepted row shapes (comma or semicolon separated):
///   no,ad,soyad   |   no,ad soyad
/// A header row is detected by a non-numeric first column and skipped.
/// </summary>
public static class CsvOkuyucu
{
    public static List<Ogrenci> Oku(TextReader okuyucu)
    {
        var liste = new List<Ogrenci>();
        var gorulen = new HashSet<int>();
        string? satir;
        int satirNo = 0;

        while ((satir = okuyucu.ReadLine()) != null)
        {
            satirNo++;
            satir = satir.Trim().TrimStart('﻿');
            if (satir.Length == 0 || satir.StartsWith('#'))
                continue;

            char ayirici = satir.Contains(';') ? ';' : ',';
            var alanlar = satir.Split(ayirici).Select(a => a.Trim().Trim('"')).ToArray();

            if (!int.TryParse(alanlar[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int no))
            {
                if (liste.Count == 0)
                    continue; // header row
                throw new FormatException($"Satır {satirNo}: öğrenci numarası okunamadı: '{alanlar[0]}'");
            }

            if (alanlar.Length < 2 || alanlar[1].Length == 0)
                throw new FormatException($"Satır {satirNo}: öğrenci adı eksik.");

            if (!gorulen.Add(no))
                throw new FormatException($"Satır {satirNo}: {no} numarası birden fazla kez geçiyor.");

            string ad, soyad;
            if (alanlar.Length >= 3 && alanlar[2].Length > 0)
            {
                ad = alanlar[1];
                soyad = alanlar[2];
            }
            else
            {
                // "Ad Soyad" in one column: the last word is the surname.
                int bosluk = alanlar[1].LastIndexOf(' ');
                ad = bosluk < 0 ? alanlar[1] : alanlar[1][..bosluk].Trim();
                soyad = bosluk < 0 ? "" : alanlar[1][(bosluk + 1)..];
            }

            liste.Add(new Ogrenci { No = no, Ad = ad, Soyad = soyad });
        }

        return liste.OrderBy(o => o.No).ToList();
    }

    public static List<Ogrenci> DosyadanOku(string yol)
    {
        using var okuyucu = new StreamReader(yol);
        return Oku(okuyucu);
    }
}
