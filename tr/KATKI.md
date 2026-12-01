# Katkıda bulunma

[English](../en/CONTRIBUTING.md) | **Türkçe**

csharp-utils projesini geliştirmek için zaman ayırdığınız için teşekkürler. Hata
bildirimleri, düzeltmeler ve yeni yardımcılar memnuniyetle karşılanır.

## Pull request açmadan önce

1. Küçük bir düzeltmeden büyük her şey için önce bir issue açın; API
   üzerinde birlikte karar verelim.
2. Derleyip testleri çalıştırın:

   ```sh
   dotnet test en/code/CSharp.Utils.sln
   dotnet test tr/kodlar/CSharp.Utils.sln
   ```

3. Her değişiklik iki ağaca da girer: `en/code` (İngilizce yorumlar) ve
   `tr/kodlar` (aynı kod, Türkçe yorumlarla). Public bir fonksiyon ekler ya da
   değiştirirseniz modülün README'sini ikisinde de güncelleyin.

## Kod stili

- Nullable referans tipleri açık ve uyarılar hata sayılır; derleme temiz kalmalı.
- Her public üyeye bir XML doc yorumu yazın (derleme bunu zorunlu tutar).
- Dosya kapsamlı (file-scoped) namespace kullanın.
- Yeni kod, ilgili `tests/` projesinde xUnit testleriyle birlikte gelir.
- Biçimlendirme `.editorconfig` dosyasına uyar.

## Commit mesajları

Modül adını kapsam olarak kullanan
[Conventional Commits](https://www.conventionalcommits.org/tr/) biçimi;
örneğin `feat(extensions): add ToSentenceCase` ya da
`fix(validation): accept lower-case IBANs`.
