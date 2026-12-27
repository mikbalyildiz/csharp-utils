using System;
using System.Text;

namespace TurkceNET
{
    /// <summary>
    /// Türkçe metin işlemleri: büyük-küçük harf, ASCII'ye çevirme, slug ve arama.
    /// (Turkish text operations: casing, ASCII folding, slugs and search.)
    /// </summary>
    /// <remarks>
    /// Hiçbir metot işletim sisteminin kültür verisine (ICU) dayanmaz; Docker'da
    /// <c>InvariantGlobalization</c> açıkken de aynı sonucu verir.
    /// (No method relies on the operating system's culture data (ICU); the results
    /// are the same in Docker with <c>InvariantGlobalization</c> turned on.)
    /// </remarks>
    public static class Turkce
    {
        /// <summary>
        /// Metni Türkçe kurallarla büyük harfe çevirir: i → İ, ı → I.
        /// (Upper-cases text with Turkish rules: i → İ, ı → I.)
        /// </summary>
        public static string BuyukHarf(string metin)
        {
            if (metin is null) throw new ArgumentNullException(nameof(metin));
            var sb = new StringBuilder(metin.Length);
            foreach (char c in metin)
            {
                sb.Append(Buyuk(c));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Metni Türkçe kurallarla küçük harfe çevirir: I → ı, İ → i.
        /// (Lower-cases text with Turkish rules: I → ı, İ → i.)
        /// </summary>
        public static string KucukHarf(string metin)
        {
            if (metin is null) throw new ArgumentNullException(nameof(metin));
            var sb = new StringBuilder(metin.Length);
            for (int i = 0; i < metin.Length; i++)
            {
                char c = metin[i];
                // "I" + birleşen nokta (U+0307), ayrı yazılmış "İ" demektir.
                // ("I" followed by a combining dot (U+0307) is a decomposed "İ".)
                if (c == 'I' && i + 1 < metin.Length && metin[i + 1] == '\u0307')
                {
                    sb.Append('i');
                    i++;
                    continue;
                }
                sb.Append(Kucuk(c));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Her kelimenin ilk harfini büyük, kalanını küçük yapar: "ışık İZMİR" → "Işık İzmir".
        /// (Capitalises the first letter of each word and lowers the rest: "ışık İZMİR" → "Işık İzmir".)
        /// </summary>
        /// <remarks>
        /// Kesme işaretinden sonraki ek küçük kalır: "ANKARA'DA" → "Ankara'da".
        /// (A suffix after an apostrophe stays lower case: "ANKARA'DA" → "Ankara'da".)
        /// </remarks>
        public static string BasHarfBuyuk(string metin)
        {
            if (metin is null) throw new ArgumentNullException(nameof(metin));
            var sb = new StringBuilder(metin.Length);
            bool kelimeBasi = true;
            foreach (char c in metin)
            {
                if (char.IsLetter(c))
                {
                    sb.Append(kelimeBasi ? Buyuk(c) : Kucuk(c));
                    kelimeBasi = false;
                }
                else
                {
                    sb.Append(c);
                    kelimeBasi = c != '\'' && c != '’' && !char.IsDigit(c);
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Türkçe harfleri ASCII karşılıklarına çevirir: "Çağrı Şükür" → "Cagri Sukur".
        /// Dosya adı, kullanıcı adı ve eski sistemlere veri aktarımı için kullanılır.
        /// (Turns Turkish letters into their ASCII forms: "Çağrı Şükür" → "Cagri Sukur".
        /// Used for file names, user names and exports to legacy systems.)
        /// </summary>
        public static string Ascii(string metin)
        {
            if (metin is null) throw new ArgumentNullException(nameof(metin));
            var sb = new StringBuilder(metin.Length);
            for (int i = 0; i < metin.Length; i++)
            {
                char c = metin[i];
                if (c == '\u0307') continue; // ayrı yazılmış İ'nin noktası (the dot of a decomposed İ)
                sb.Append(AsciiHarf(c));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Web adresinde kullanılabilecek bir slug üretir: "Çağrı'nın İlk Yazısı!" → "cagrinin-ilk-yazisi".
        /// (Makes a URL-safe slug: "Çağrı'nın İlk Yazısı!" → "cagrinin-ilk-yazisi".)
        /// </summary>
        /// <param name="metin">Başlık ya da ad. (A title or a name.)</param>
        /// <param name="enUzun">
        /// En fazla karakter; kelime ortasından kesilmez. 0 sınırsız demektir.
        /// (Maximum length; words are never cut in half. 0 means no limit.)
        /// </param>
        public static string Slug(string metin, int enUzun = 0)
        {
            if (metin is null) throw new ArgumentNullException(nameof(metin));
            if (enUzun < 0) throw new ArgumentOutOfRangeException(nameof(enUzun));
            string sade = Ascii(KucukHarf(metin));
            var sb = new StringBuilder(sade.Length);
            bool tire = false;
            foreach (char c in sade)
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    if (tire && sb.Length > 0) sb.Append('-');
                    sb.Append(c);
                    tire = false;
                }
                else if (c != '\'' && c != '’')
                {
                    // Kesme işareti kelimeyi bölmez: "Çağrı'nın" → "cagrinin".
                    // (An apostrophe does not split a word: "Çağrı'nın" → "cagrinin".)
                    tire = true;
                }
            }
            string slug = sb.ToString();
            if (enUzun > 0 && slug.Length > enUzun)
            {
                int kes = slug.LastIndexOf('-', enUzun);
                slug = kes > 0 ? slug.Substring(0, kes) : slug.Substring(0, enUzun);
            }
            return slug;
        }

        /// <summary>
        /// Aramada kullanılan sade biçim: küçük harf, Türkçe kurallarla.
        /// <paramref name="aksanSiz"/> açıksa "şehir" ile "sehir" aynı sayılır.
        /// (The plain form used for searching: lower case with Turkish rules.
        /// When <paramref name="aksanSiz"/> is set, "şehir" and "sehir" are treated as equal.)
        /// </summary>
        public static string AramaBicimi(string metin, bool aksanSiz = false)
        {
            string k = KucukHarf(metin);
            return aksanSiz ? Ascii(k).Replace('ı', 'i') : k;
        }

        /// <summary>
        /// Büyük-küçük harfe bakmadan Türkçe arama yapar: "İSTANBUL" içinde "istanbul" bulunur.
        /// (Searches with Turkish case-insensitivity: "istanbul" is found in "İSTANBUL".)
        /// </summary>
        public static bool Icerir(string metin, string aranan, bool aksanSiz = false)
        {
            if (metin is null) throw new ArgumentNullException(nameof(metin));
            if (aranan is null) throw new ArgumentNullException(nameof(aranan));
            return AramaBicimi(metin, aksanSiz).IndexOf(AramaBicimi(aranan, aksanSiz), StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// İki metnin Türkçe kurallarla, büyük-küçük harfe bakmadan eşit olup olmadığını söyler.
        /// (Tells whether two texts are equal under Turkish rules, ignoring case.)
        /// </summary>
        public static bool Esit(string? a, string? b, bool aksanSiz = false)
        {
            if (a is null || b is null) return a is null && b is null;
            return string.Equals(AramaBicimi(a, aksanSiz), AramaBicimi(b, aksanSiz), StringComparison.Ordinal);
        }

        /// <summary>Tek bir harfi Türkçe kurallarla büyütür. (Upper-cases one letter with Turkish rules.)</summary>
        public static char Buyuk(char c) => c switch
        {
            'i' => 'İ',
            'ı' => 'I',
            _ => char.ToUpperInvariant(c),
        };

        /// <summary>Tek bir harfi Türkçe kurallarla küçültür. (Lower-cases one letter with Turkish rules.)</summary>
        public static char Kucuk(char c) => c switch
        {
            'I' => 'ı',
            'İ' => 'i',
            _ => char.ToLowerInvariant(c),
        };

        private static char AsciiHarf(char c) => c switch
        {
            'ç' => 'c', 'Ç' => 'C',
            'ğ' => 'g', 'Ğ' => 'G',
            'ı' => 'i', 'İ' => 'I',
            'ö' => 'o', 'Ö' => 'O',
            'ş' => 's', 'Ş' => 'S',
            'ü' => 'u', 'Ü' => 'U',
            // Eski metinlerde sık görülen şapkalı harfler.
            // (Circumflex letters that are common in older texts.)
            'â' => 'a', 'Â' => 'A',
            'î' => 'i', 'Î' => 'I',
            'û' => 'u', 'Û' => 'U',
            _ => c,
        };
    }
}
