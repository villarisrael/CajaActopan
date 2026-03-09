using CajaActopan.Models;
using iText.IO.Font.Constants;
using iText.IO.Image;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Borders;
using iText.Layout.Element;
using iText.Layout.Properties;

namespace CajaActopan.Helpers;

public static class PdfRecibo
{
    private static readonly Color ColorMorena = new DeviceRgb(108, 14, 32);
    private static readonly Color ColorDorado = new DeviceRgb(200, 169, 81);

    public static byte[] Generar(
        ReciboMaestro recibo,
        List<VDetalle> detalles,
        Empresa empresa,
        string cajeroNombre,
        string telefono,
        string horarios,
        string? logoPath)
    {
        using var ms = new MemoryStream();
        var writer = new PdfWriter(ms);
        var pdf = new PdfDocument(writer);
        var doc = new Document(pdf, PageSize.LETTER);
        doc.SetMargins(20, 20, 20, 20);

        var fontBold = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
        var fontNormal = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        // ── ENCABEZADO ──────────────────────────────────────────────
        var tblHeader = new Table(UnitValue.CreatePercentArray(new float[] { 25, 50, 25 }))
            .UseAllAvailableWidth().SetBorder(Border.NO_BORDER);

        // Logo
        if (logoPath != null && File.Exists(logoPath))
        {
            var imgData = ImageDataFactory.Create(logoPath);
            var img = new iText.Layout.Element.Image(imgData).ScaleToFit(90, 70);
            tblHeader.AddCell(NoBorder(img));
        }
        else
        {
            tblHeader.AddCell(NoBorder(""));
        }

        // Datos empresa
        var colEmpresa = new Cell().SetBorder(Border.NO_BORDER)
            .Add(new Paragraph(empresa.Municipio + ", HIDALGO, MÉXICO").SetFont(fontBold).SetFontSize(9))
            .Add(new Paragraph(empresa.RazonSocial ?? "").SetFont(fontBold).SetFontSize(9))
            .Add(new Paragraph($"{empresa.Colonia}, C.P. {empresa.CP}").SetFont(fontBold).SetFontSize(8))
            .Add(new Paragraph($"{empresa.Calle} {empresa.NoExt}").SetFont(fontBold).SetFontSize(8))
            .Add(new Paragraph("RECIBO DE PAGO").SetFont(fontBold).SetFontSize(13).SetFontColor(ColorMorena));
        tblHeader.AddCell(colEmpresa);

        // Serie - Folio
        var colFolio = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.RIGHT)
            .Add(new Paragraph(recibo.Serie).SetFont(fontBold).SetFontSize(14).SetFontColor(ColorMorena))
            .Add(new Paragraph(recibo.Folio.ToString()).SetFont(fontBold).SetFontSize(18).SetFontColor(ColorMorena));
        if (recibo.Cancelado == "C")
            colFolio.Add(new Paragraph("CANCELADO").SetFont(fontBold).SetFontSize(10));
        tblHeader.AddCell(colFolio);
        doc.Add(tblHeader);

        // ── DATOS CONTRIBUYENTE ──────────────────────────────────────
        doc.Add(new Paragraph(" ").SetFontSize(4));
        var tblUser = new Table(UnitValue.CreatePercentArray(new float[] { 60, 40 }))
            .UseAllAvailableWidth().SetBorder(Border.NO_BORDER);
        tblUser.AddCell(NoBorder($"NOMBRE: {recibo.Nombre}").SetFont(fontNormal).SetFontSize(9));
        tblUser.AddCell(NoBorder($"FECHA DE PAGO: {recibo.Fecha:dd/MM/yyyy}").SetFont(fontNormal).SetFontSize(9).SetTextAlignment(TextAlignment.RIGHT));
        doc.Add(tblUser);

        // ── ORDEN DE INGRESO ORIGEN ──────────────────────────────────
        if (!string.IsNullOrEmpty(recibo.SerieOrdIngreso) && recibo.FolioOrdIngreso > 0)
        {
            doc.Add(new Paragraph(" ").SetFontSize(3));
            var tblOI = new Table(UnitValue.CreatePercentArray(new float[] { 30, 10, 15, 10, 35 }))
                .UseAllAvailableWidth().SetBorder(Border.NO_BORDER);
            tblOI.AddCell(HeaderCell("ORDEN DE INGRESO"));
            tblOI.AddCell(DataCell(recibo.SerieOrdIngreso ?? ""));
            tblOI.AddCell(HeaderCell("FOLIO"));
            tblOI.AddCell(DataCell(recibo.FolioOrdIngreso.ToString()));
            tblOI.AddCell(NoBorder(""));
            doc.Add(tblOI);
        }

        // ── TABLA DETALLE ────────────────────────────────────────────
        doc.Add(new Paragraph(" ").SetFontSize(3));
        var tblDet = new Table(UnitValue.CreatePercentArray(new float[] { 8, 42, 25, 25 }))
            .UseAllAvailableWidth();
        tblDet.AddHeaderCell(HeaderCell("Cant."));
        tblDet.AddHeaderCell(HeaderCell("Concepto"));
        tblDet.AddHeaderCell(HeaderCell("Importe").SetTextAlignment(TextAlignment.RIGHT));
        tblDet.AddHeaderCell(HeaderCell("Monto").SetTextAlignment(TextAlignment.RIGHT));

        foreach (var d in detalles)
        {
            tblDet.AddCell(DataCell(d.Cantidad.ToString()));
            tblDet.AddCell(DataCell(d.Concepto));
            tblDet.AddCell(DataCell(d.Importe.ToString("C")).SetTextAlignment(TextAlignment.RIGHT));
            tblDet.AddCell(DataCell(d.MontoSindescuento.ToString("C")).SetTextAlignment(TextAlignment.RIGHT));

            // Fila SAT
            var satCell = new Cell(1, 4).SetBorder(Border.NO_BORDER)
                .Add(new Paragraph($"Partida: {d.Partida}  |  Clave SAT: {d.ClaveSat}  |  Unidad SAT: {d.UnidadSat}")
                    .SetFont(fontNormal).SetFontSize(6));
            tblDet.AddCell(satCell);
        }
        doc.Add(tblDet);

        // ── TOTALES ──────────────────────────────────────────────────
        doc.Add(new Paragraph(" ").SetFontSize(4));
        var tblTot = new Table(UnitValue.CreatePercentArray(new float[] { 65, 35 }))
            .UseAllAvailableWidth().SetBorder(Border.NO_BORDER);
        tblTot.AddCell(NoBorder(""));
        tblTot.AddCell(NoBorder($"Subtotal: {recibo.Subtotal:C}").SetFont(fontBold).SetFontSize(9).SetTextAlignment(TextAlignment.RIGHT));
        tblTot.AddCell(NoBorder(""));
        tblTot.AddCell(NoBorder($"IVA: {recibo.IVA:C}").SetFont(fontNormal).SetFontSize(9).SetTextAlignment(TextAlignment.RIGHT));
        tblTot.AddCell(NoBorder(""));
        tblTot.AddCell(NoBorder($"TOTAL: {recibo.Total:C}").SetFont(fontBold).SetFontSize(11).SetFontColor(ColorMorena).SetTextAlignment(TextAlignment.RIGHT));
        doc.Add(tblTot);

        // ── TOTAL EN LETRAS ──────────────────────────────────────────
        doc.Add(new Paragraph($"IMPORTE CON LETRA: {ClsConv.EnLetras(recibo.Total)}")
            .SetFont(fontBold).SetFontSize(8));

        // ── PIE ──────────────────────────────────────────────────────
        doc.Add(new Paragraph(" ").SetFontSize(4));
        doc.Add(new Paragraph($"Gracias por su pago, le atendió: {cajeroNombre}")
            .SetFont(fontNormal).SetFontSize(7));
        doc.Add(new Paragraph($"TELÉFONO: {telefono}  |  {horarios}")
            .SetFont(fontNormal).SetFontSize(7));

        // ── FIRMA ─────────────────────────────────────────────────────
        doc.Add(new Paragraph(" ").SetFontSize(8));
        var tblFirma = new Table(UnitValue.CreatePercentArray(new float[] { 40, 20, 40 }))
            .UseAllAvailableWidth().SetBorder(Border.NO_BORDER);
        tblFirma.AddCell(NoBorder(""));
        tblFirma.AddCell(new Cell().SetHeight(40).SetBorder(new SolidBorder(1))
            .Add(new Paragraph("Firma del cajero").SetFontSize(7).SetFont(fontNormal)
                .SetTextAlignment(TextAlignment.CENTER)));
        tblFirma.AddCell(NoBorder(""));
        doc.Add(tblFirma);

        doc.Close();
        return ms.ToArray();
    }

    // ── helpers ────────────────────────────────────────────────────
    private static Cell NoBorder(string txt) =>
        new Cell().SetBorder(Border.NO_BORDER).Add(new Paragraph(txt));

    private static Cell NoBorder(iText.Layout.Element.Image img) =>
        new Cell().SetBorder(Border.NO_BORDER).Add(img);

    private static Cell HeaderCell(string txt) =>
        new Cell().SetBackgroundColor(ColorMorena)
            .Add(new Paragraph(txt)
                .SetFontSize(8).SetFont(PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD)));

    private static Cell DataCell(string txt) =>
        new Cell().SetBorder(Border.NO_BORDER)
            .Add(new Paragraph(txt).SetFontSize(8));
}
