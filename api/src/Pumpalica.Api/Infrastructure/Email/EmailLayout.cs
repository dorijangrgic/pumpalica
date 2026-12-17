namespace Pumpalica.Api.Infrastructure.Email;

/// <summary>Wraps an e-mail's HTML body in a simple branded layout that renders well in most mail clients.</summary>
internal static class EmailLayout
{
    public static string Wrap(string bodyHtml) => $$"""
        <!DOCTYPE html>
        <html lang="hr">
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"></head>
        <body style="margin:0;padding:0;background:#f5f5f4;">
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f5f5f4;padding:24px 12px;">
            <tr><td align="center">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;background:#ffffff;border-radius:12px;font-family:'Plus Jakarta Sans',Segoe UI,Helvetica,Arial,sans-serif;color:#1c1917;font-size:16px;line-height:1.5;">
                <tr><td style="padding:24px 28px 0;font-size:20px;font-weight:800;color:#C2410C;">Pumpalica</td></tr>
                <tr><td style="padding:12px 28px 28px;">{{bodyHtml}}</td></tr>
              </table>
              <p style="font-family:Segoe UI,Helvetica,Arial,sans-serif;font-size:12px;color:#78716c;margin:16px 0 0;">Ovaj e-mail poslan je automatski, nemoj odgovarati na njega.</p>
            </td></tr>
          </table>
        </body>
        </html>
        """;
}
