using System.Text;

namespace Projekt.Services
{
    // 10 Izvoz programa izleta v PDF (ČLAN 2).
    // Preprost generator PDF dokumenta brez zunanjih knjižnic: naslov in vrstice besedila,
    // po potrebi na več straneh (A4, pisava Helvetica).
    public static class PdfIzvoz
    {
        private const int VrsticNaStran = 48;

        public static byte[] Ustvari(string naslov, IReadOnlyList<string> vrstice)
        {
            var strani = new List<List<string>>();
            for (int i = 0; i < Math.Max(1, vrstice.Count); i += VrsticNaStran)
            {
                strani.Add(vrstice.Skip(i).Take(VrsticNaStran).ToList());
            }

            // Objekti: 1 katalog, 2 drevo strani, 3 pisava, potem za vsako stran: stran + vsebina.
            var objekti = new List<byte[]>();
            var otroci = string.Join(" ", strani.Select((_, i) => $"{4 + i * 2} 0 R"));

            objekti.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
            objekti.Add(Ascii($"<< /Type /Pages /Kids [{otroci}] /Count {strani.Count} >>"));
            objekti.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));

            for (int s = 0; s < strani.Count; s++)
            {
                var vsebina = new List<byte>();
                vsebina.AddRange(Ascii("BT\n"));
                if (s == 0)
                {
                    vsebina.AddRange(Ascii("/F1 18 Tf\n50 790 Td\n"));
                    vsebina.AddRange(Besedilo(naslov));
                    vsebina.AddRange(Ascii("/F1 11 Tf\n0 -30 Td\n"));
                }
                else
                {
                    vsebina.AddRange(Ascii("/F1 11 Tf\n50 790 Td\n"));
                }
                foreach (var vrstica in strani[s])
                {
                    vsebina.AddRange(Besedilo(vrstica));
                    vsebina.AddRange(Ascii("0 -15 Td\n"));
                }
                vsebina.AddRange(Ascii($"ET\nBT /F1 9 Tf 50 30 Td ({s + 1}/{strani.Count}) Tj ET\n"));

                int stVsebine = 5 + s * 2;
                objekti.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {stVsebine} 0 R >>"));
                var tok = new List<byte>();
                tok.AddRange(Ascii($"<< /Length {vsebina.Count} >>\nstream\n"));
                tok.AddRange(vsebina);
                tok.AddRange(Ascii("\nendstream"));
                objekti.Add(tok.ToArray());
            }

            var izhod = new List<byte>();
            izhod.AddRange(Ascii("%PDF-1.4\n"));
            var odmiki = new List<int>();
            for (int i = 0; i < objekti.Count; i++)
            {
                odmiki.Add(izhod.Count);
                izhod.AddRange(Ascii($"{i + 1} 0 obj\n"));
                izhod.AddRange(objekti[i]);
                izhod.AddRange(Ascii("\nendobj\n"));
            }
            int xref = izhod.Count;
            var tabela = new StringBuilder();
            tabela.Append($"xref\n0 {objekti.Count + 1}\n0000000000 65535 f \n");
            foreach (int o in odmiki)
            {
                tabela.Append($"{o:D10} 00000 n \n");
            }
            tabela.Append($"trailer\n<< /Size {objekti.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
            izhod.AddRange(Ascii(tabela.ToString()));
            return izhod.ToArray();
        }

        private static byte[] Ascii(string s) => Encoding.ASCII.GetBytes(s);

        // Vrstica besedila kot ukaz (…) Tj, s pretvorbo šumnikov v kodiranje WinAnsi.
        private static byte[] Besedilo(string s)
        {
            var b = new List<byte> { (byte)'(' };
            foreach (char c in s)
            {
                switch (c)
                {
                    case '(': case ')': case '\\': b.Add((byte)'\\'); b.Add((byte)c); break;
                    case 'Š': b.Add(0x8A); break;
                    case 'š': b.Add(0x9A); break;
                    case 'Ž': b.Add(0x8E); break;
                    case 'ž': b.Add(0x9E); break;
                    case 'Č': case 'Ć': b.Add((byte)'C'); break;
                    case 'č': case 'ć': b.Add((byte)'c'); break;
                    case 'Đ': b.Add((byte)'D'); break;
                    case 'đ': b.Add((byte)'d'); break;
                    default: b.Add(c < 128 ? (byte)c : (byte)'?'); break;
                }
            }
            b.AddRange(Ascii(") Tj\n"));
            return b.ToArray();
        }
    }
}
