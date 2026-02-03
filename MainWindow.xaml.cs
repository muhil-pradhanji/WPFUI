using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using System.Diagnostics;
using System.IO;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf.AcroForms;
using System.Collections.ObjectModel;

namespace newsigma
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public ObservableCollection<ScanRow> ScanRow1 { get; set; } = new ObservableCollection<ScanRow>();
        public ObservableCollection<InspectionRow> InspectionRows { get; set; } = new ObservableCollection<InspectionRow>();
        public string filePath = "D:\\txtfiles\\sigmafakedata.txt";


        public MainWindow()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            InitializeComponent();
        }

        public class InspectionRow
        {
            public string IndicationNo { get; set; }
            public string Scan { get; set; }
            public string Angle { get; set; }
            public string Amp { get; set; }
            public string DA { get; set; }
            public string PA { get; set; }
            public string SA { get; set; }
            public string SMR { get; set; }
            public string UMR { get; set; }
            public string IMR { get; set; }
            public string IUMR { get; set; }
            public string Type { get; set; }
            public string Result { get; set; }
            public string Fig { get; set; }
        }
        public class ScanRow
        {
            public string Type { get; set; }
            public string ElementQTY { get; set; }
            public string Element { get; set; }
            public string MinAngle { get; set; }
            public string MaxAngle { get; set; }
            public string Resolution { get; set; }
            public string IndexOffset { get; set; }

        }

        

        private void genratepdf_Click(object sender, RoutedEventArgs e)
        {
            PdfDocument document = new PdfDocument();
            document.Info.Title = "Dhvani Report";

            double margin = 40;
            int pageNumber = 1;
            int figureCounter = 1; // Add this at the top of your PDF generation logic


            XFont titleFont = new XFont("segoe UI", 14, XFontStyle.Bold);
            XFont textFont = new XFont("segoe UI", 10, XFontStyle.Bold);
            XFont valueFont = new XFont("segoe UI", 10, XFontStyle.Regular);
            XFont tableFont = new XFont("segoe UI", 8, XFontStyle.Regular);

            bool select = true;            // main condition
            bool showIndexOffset = true;
            bool showGroup = true;


            string[] columnHeaders1 = {
    "Indication No", "Scan (mm)","Ang/VPA", "Amp %","DA","PA","SA",
    "S(M-R)", "U(M-R)", "I(M-R)", "Type", "Group","Result"
};

            string[] columnHeaders2 = {
    "Indication No", "Scan (mm)", "Ang/VPA", "Amp %", "DA", "PA", "SA",
    "S(M-R)", "U(M-R)", "I(M-R)", "Index Offset", "Type", "Group", "Result"
};

            string[] columnHeaders;

            if (select)
            {
                List<string> tempHeaders = new List<string>(columnHeaders1);

                // Hide Group if needed
                if (!showGroup)
                    tempHeaders.Remove("Group");

                columnHeaders = tempHeaders.ToArray();
            }
            else
            {
                List<string> tempHeaders = new List<string>(columnHeaders2);

                // Hide Index Offset
                if (!showIndexOffset)
                    tempHeaders.Remove("Index Offset");

                // Hide Group
                if (!showGroup)
                    tempHeaders.Remove("Group");

                columnHeaders = tempHeaders.ToArray();
            }




            string[] lines = File.ReadAllLines(this.filePath);

            // Initialize a 2D array with rows = number of lines, columns = 14
            int rowCount = lines.Length;
            int columnCount = columnHeaders.Length;
            string[,] data = new string[rowCount, columnCount];

            for (int i = 0; i < rowCount; i++)
            {
                string[] columns = lines[i].Split(' ');  // Split line by comma
                for (int j = 0; j < Math.Min(columns.Length, columnCount); j++)
                {
                    data[i, j] = columns[j].Trim();
                }
            }


            List<string[]> scanData = new List<string[]>();

            foreach (var row in ScanRow1)
            {
                if (!string.IsNullOrWhiteSpace(row.Type))
                {
                    scanData.Add(new string[]
                    {
                        row.Type, row.ElementQTY, row.Element, row.MinAngle, row.MaxAngle, row.Resolution,row.IndexOffset
                    });
                }
            }

            if (scanData.Count == 0)
            {
                MessageBox.Show("No inspection data entered or loaded from file.");
                return;
            }

            int totalRows = data.GetLength(0);
            int rowsPerPage = 25;
            int startRow = 0;

            string imageFolderPath = "D:\\ReportImages";
            string[] imageFiles = Directory.GetFiles(imageFolderPath, "*.png");
            int currentImageIndex = 0;

            bool isFirstPage = true;
            bool commentDrawn = false;

            PdfPage lastPage = null;
            XGraphics lastGfx = null;
 


            while (startRow < totalRows || currentImageIndex < imageFiles.Length)
            {
                PdfPage page = document.AddPage();
                XGraphics gfx = XGraphics.FromPdfPage(page);

                //  Save last page and gfx to use footer after loop
                lastPage = page;
                lastGfx = gfx;

                double y = margin;

                if (isFirstPage)
                {
                    y = DrawHeader(gfx, page, margin, y, titleFont, tableFont, valueFont, textFont, scanData);
                    isFirstPage = false;
                }

                if (startRow < totalRows)
                {
                    int rowsRemaining = totalRows - startRow;
                    int rowsThisPage = Math.Min(rowsPerPage, rowsRemaining);

                    double usableHeight = page.Height - margin - 130;
                    double cellHeight = 25;

                    // Prevent negative available rows
                    int availableRows = Math.Max(0, (int)((usableHeight - y) / cellHeight));
                    rowsThisPage = Math.Min(availableRows, rowsThisPage);

                    if (rowsThisPage > 0)
                    {
                        string[,] pageData = new string[rowsThisPage, columnHeaders.Length];
                        for (int r = 0; r < rowsThisPage; r++)
                        {
                            for (int c = 0; c < columnHeaders.Length; c++)
                            {
                                pageData[r, c] = data[startRow + r, c];
                            }
                        }

                        y = DrawInspectionResultTable(gfx, page, margin, y, tableFont, pageData, columnHeaders);
                        startRow += rowsThisPage;
                    }

                }


                bool skipImages = false;

                if (startRow >= totalRows && !commentDrawn)
                {
                    bool didFit;
                    double testY = DrawCommentBox(gfx, page, margin, y, out didFit);

                    if (didFit)
                    {
                        y = testY;
                        commentDrawn = true;

                        // ✅ Force images to wait until next page
                        skipImages = true;
                    }
                    else
                    {
                        // ❌ Not enough space, so don't draw here
                        // On next loop when new page is created, draw there
                        skipImages = true;
                    }
                }

                // ✅ Draw images only if comment box has already been drawn
                if (commentDrawn && !skipImages)
                {
                    y = margin; // reset top position
                    DrawImagesOnCurrentPage(gfx, page, margin, ref y, imageFiles, ref currentImageIndex, ref figureCounter);
                }
               
                //  Page border shown on every page
                DrawPageBorderOnly(gfx, page);

                DrawPageNumberOnly(gfx, page, margin, pageNumber);
                pageNumber++;
               
            }

            if (lastPage != null && lastGfx != null)
            {
                DrawFooter(lastGfx, lastPage, margin, pageNumber - 1);
            }

          

            string outputPath = "D:\\workplace\\DhvaniReport.pdf";
            document.Save(outputPath);
            MessageBox.Show("PDF generated successfully:\n" + outputPath);
        }




        private void btnSetData_Click(object sender, RoutedEventArgs e)
        {

            if (File.Exists(this.filePath))
            {
                var lines = File.ReadAllLines(this.filePath);
                InspectionRows.Clear(); // Clear old data if any
                foreach (var line in lines)
                {
                    var parts = line.Split(' ');

                    if (parts.Length >= 14)
                    {
                        InspectionRows.Add(new InspectionRow
                        {
                            IndicationNo = parts[0],
                            Scan = parts[1],
                            Angle = parts[2],
                            Amp = parts[3],
                            DA = parts[4],
                            PA = parts[5],
                            SA = parts[6],
                            SMR = parts[7],
                            UMR = parts[8],
                            IMR = parts[9],
                            IUMR = parts[10],
                            Type = parts[11],
                            Result = parts[12],
                            Fig = parts[13]
                        });
                    }
                }

            }
            else
            {
                MessageBox.Show("File not exist!!!");
            }
        }


        // header
        private double DrawHeader(XGraphics gfx, PdfPage page, double margin, double y, XFont titleFont, XFont tableFont, XFont valueFont, XFont textfont, List<String[]> scanData)
        {
            double pageWidth = page.Width;
            double pageHeight = page.Height;

            string logpath = "C:\\Users\\Dhvani\\Downloads\\image (1).png";

            if (File.Exists(logpath))
            {
                XImage logo = XImage.FromFile(logpath);
                gfx.DrawImage(logo, margin - 8, y - 25, 60, 60);


            }
            if (!string.IsNullOrEmpty(selectedImagePath) && File.Exists(selectedImagePath))
            {
                XImage logo2 = XImage.FromFile(selectedImagePath);

                double logo2Width = 100;
                double logo2Height = 60;

                // Align to right side
                double logo2X = page.Width - margin - logo2Width;
                double logo2Y = y - 25;

                gfx.DrawImage(logo2, logo2X, logo2Y, logo2Width, logo2Height);
            }

            gfx.DrawString("PAUT ADR Analysis Report", titleFont, XBrushes.Black,
                new XRect(margin, y - 9, page.Width - 2 * margin, 20), XStringFormats.TopCenter);

            y += 40;

            double columnWidth = 191.5;
            double topLabelWidth = 100;
            double topValueWidth = columnWidth - topLabelWidth - 8;
            double toprowHeight = 20;
            double x1 = margin - 30;

            string[,] topTable = new string[,]
            {
        { "Report Date:", this.dpReportDate.SelectedDate?.ToString("dd/MM/yyyy") ?? "",
          "Inspection Date:", this.dpInspectiontDate.SelectedDate?.ToString("dd/MM/yyyy") ?? "",
          "Caliberation Due Date:", this.dpcaliberationduedate.SelectedDate?.ToString("dd/MM/yyyy"), "", "" }
            };

            int rowsTop = topTable.GetLength(0);
            XPen pen1 = new XPen(XColors.LightGray);

            for (int i = 0; i < rowsTop; i++)
            {
                string[] labels = new string[4];
                string[] values = new string[4];

                for (int j = 0; j < 4; j++)
                {
                    labels[j] = topTable[i, j * 2];
                    values[j] = topTable[i, j * 2 + 1];
                }

                var wrappedLabels = labels.Select(l => WrapText(l, textfont, gfx, topLabelWidth)).ToArray();
                var wrappedValues = values.Select(v => WrapText(v, tableFont, gfx, topValueWidth)).ToArray();
                double leftEdgeShift = -20;
                double rightEdgeShift = 60;

                int maxLines = wrappedLabels.Concat(wrappedValues).Max(w => w.Count);
                double lineHeight = gfx.MeasureString("Ay", tableFont).Height;
                double cellHeight = Math.Max(toprowHeight, maxLines * lineHeight + 4);
                double rowY = y;

                for (int topRow = 0; topRow < rowsTop; topRow++)
                {
                    for (int colPair = 0; colPair < topTable.GetLength(1); colPair += 2)
                    {
                        string label = topTable[topRow, colPair];
                        string value = topTable[topRow, colPair + 1];

                        if (string.IsNullOrWhiteSpace(label) && string.IsNullOrWhiteSpace(value))
                            continue;

                        double totalWidthTopBox = (pageWidth - 2 * margin + 20) + leftEdgeShift + rightEdgeShift;
                        double labelWidthTopBox = totalWidthTopBox * 0.2;
                        double valueWidthTopBox = totalWidthTopBox * 0.8;

                        var labelLines = WrapText(label, textfont, gfx, labelWidthTopBox - 4);
                        var valueLines = WrapText(value, tableFont, gfx, valueWidthTopBox - 4);

                        int maxLinesTopBox = Math.Max(labelLines.Count, valueLines.Count);
                        double lineHeightTopBox = gfx.MeasureString("Ay", tableFont).Height;
                        double boxHeightTopBox = Math.Max(toprowHeight, maxLinesTopBox * lineHeightTopBox + 4);

                        double boxX = margin - 10 + leftEdgeShift;
                        double boxY = y;

                        gfx.DrawRectangle(pen1, boxX, boxY, totalWidthTopBox, boxHeightTopBox);

                        double dividerX = boxX + labelWidthTopBox;
                        gfx.DrawLine(pen1, dividerX, boxY, dividerX, boxY + boxHeightTopBox);

                        for (int k = 0; k < labelLines.Count; k++)
                        {
                            gfx.DrawString(labelLines[k], textfont, XBrushes.Black,
                                new XRect(boxX + 2, boxY + 2 + k * lineHeightTopBox, labelWidthTopBox - 4, lineHeightTopBox),
                                XStringFormats.TopLeft);
                        }

                        for (int k = 0; k < valueLines.Count; k++)
                        {
                            gfx.DrawString(valueLines[k], tableFont, XBrushes.Black,
                                new XRect(dividerX + 2, boxY + 2 + k * lineHeightTopBox, valueWidthTopBox - 4, lineHeightTopBox),
                                XStringFormats.TopLeft);
                        }

                        y += boxHeightTopBox;
                    }
                }

                y = 160;
            }
            // Define data as label-value pairs
            // Define equipment data as label-value pairs (2 per row)
            string[,] equipmentData = new string[,]
 {
    { "Instrument:", this.txtInstrument.Text, "", "" },
    { "Model:", this.txtModel.Text, "", "" },
     //{ "Inspection Soft. Ver:", this.txtInspectionSoft.Text, "", "" }
 };

            // Move y below the previous table
            y += 10;

            double equipTableX = margin - 30;
            double colWidthE = 287.2;   // Same as Job Details column width
            double labelWidthE = 100;   // Same as Job Details label width
            double valueWidthE = colWidthE - labelWidthE - 8;  // Same as Job Details value width
            double rowHeightEquip = 20;

            XFont headingFontE = new XFont("Segoe UI", 12, XFontStyle.Bold);
            XFont tableLabelFont = new XFont("Segoe UI", 10, XFontStyle.Bold);
            XFont tableValueFont = new XFont("Segoe UI", 9, XFontStyle.Regular);
            XPen penE = new XPen(XColors.LightGray);

            // Draw heading
            gfx.DrawRectangle(XPens.White, equipTableX, y, colWidthE * 2 + 1, rowHeightEquip);
            gfx.DrawString("EQUIPMENT DETAILS", headingFontE, XBrushes.Maroon,
                new XRect(equipTableX + 5, y, colWidthE * 2, rowHeightEquip), XStringFormats.TopCenter);

            y += rowHeightEquip;

            // Helper: measure wrapped text height (NO gfx parameter anymore, uses outer gfx)
            double MeasureWrappedHeight(string text, XFont font, double maxWidth)
            {
                if (string.IsNullOrWhiteSpace(text)) return 0;

                // Estimate number of lines based on string width
                double textWidth = gfx.MeasureString(text, font).Width;
                int lineCount = (int)Math.Ceiling(textWidth / maxWidth);

                double lineHeight = font.Size + 4; // add padding
                return lineCount * lineHeight;
            }

            // Draw rows
            int rowsE = equipmentData.GetLength(0);

            for (int i = 0; i < rowsE; i++)
            {
                string label1 = equipmentData[i, 0];
                string value1 = equipmentData[i, 1];
                string label2 = equipmentData[i, 2];
                string value2 = equipmentData[i, 3];

                double rowY = y;

                if (string.IsNullOrWhiteSpace(label2) && string.IsNullOrWhiteSpace(value2))
                {
                    // ---- FULL WIDTH ROW ----
                    double labelHeight = MeasureWrappedHeight(label1, tableLabelFont, labelWidthE);
                    double valueHeight = MeasureWrappedHeight(value1, tableValueFont, (colWidthE * 2) - labelWidthE - 10);

                    double rowHeightE = Math.Max(labelHeight, valueHeight);
                    if (rowHeightE < rowHeightEquip) rowHeightE = rowHeightEquip; // minimum

                    // Draw cell background
                    gfx.DrawRectangle(penE, equipTableX, rowY, colWidthE * 2, rowHeightE);
                    gfx.DrawLine(penE, equipTableX + labelWidthE + 2, rowY, equipTableX + labelWidthE + 2, rowY + rowHeightE);

                    // Draw text
                    DrawStringWrapped(gfx, label1, tableLabelFont, XBrushes.Black,
                        new XRect(equipTableX + 2, rowY + 2, labelWidthE - 20, rowHeightE));
                    DrawStringWrapped(gfx, value1, tableValueFont, XBrushes.Black,
                        new XRect(equipTableX + labelWidthE + 5, rowY + 2, (colWidthE * 2) - labelWidthE - 10, rowHeightE));

                    y += rowHeightE;
                }
                else
                {
                    // ---- TWO COLUMNS ROW ----
                    double label1Height = MeasureWrappedHeight(label1, tableLabelFont, labelWidthE);
                    double value1Height = MeasureWrappedHeight(value1, tableValueFont, valueWidthE);
                    double label2Height = MeasureWrappedHeight(label2, tableLabelFont, labelWidthE);
                    double value2Height = MeasureWrappedHeight(value2, tableValueFont, valueWidthE);

                    double rowHeightE = Math.Max(Math.Max(label1Height, value1Height), Math.Max(label2Height, value2Height));
                    if (rowHeightE < rowHeightEquip) rowHeightE = rowHeightEquip;

                    // First column
                    gfx.DrawRectangle(penE, equipTableX, rowY, colWidthE, rowHeightE);
                    gfx.DrawLine(penE, equipTableX + labelWidthE + 2, rowY, equipTableX + labelWidthE + 2, rowY + rowHeightE);
                    DrawStringWrapped(gfx, label1, tableLabelFont, XBrushes.Black,
                        new XRect(equipTableX + 2, rowY + 2, labelWidthE, rowHeightE));
                    DrawStringWrapped(gfx, value1, tableValueFont, XBrushes.Black,
                        new XRect(equipTableX + labelWidthE + 5, rowY + 2, valueWidthE, rowHeightE));

                    // Second column
                    gfx.DrawRectangle(penE, equipTableX + colWidthE, rowY, colWidthE, rowHeightE);
                    gfx.DrawLine(penE, equipTableX + colWidthE + labelWidthE + 11, rowY, equipTableX + colWidthE + labelWidthE + 11, rowY + rowHeightE);
                    DrawStringWrapped(gfx, label2, tableLabelFont, XBrushes.Black,
                        new XRect(equipTableX + colWidthE + 2, rowY + 2, labelWidthE - 20, rowHeightE));
                    DrawStringWrapped(gfx, value2, tableValueFont, XBrushes.Black,
                        new XRect(equipTableX + colWidthE + labelWidthE + 5, rowY + 2, valueWidthE, rowHeightE));

                    y += rowHeightE;
                }
            }

            y += 10; // spacing after table


            // >>>>>>>>>>>>>> JOB DETAILS TABLE <<<<<<<<<<<<<<<
            double colWidth = 287.2;
            double labelWidth = 100;
            double valueWidth = colWidth - labelWidth - 8;
            double rowHeightJob = 20;
            double x = margin - 30;

            string[,] columnItems = new string[,]
            {
        { "Report no:", this.txtreportno.Text, "Technician:", this.txttechnician.Text },
        { "Customer:", this.txtcustomer.Text, "Line/Joint no:", this.txtlinejointno.Text },
        { "Project:", this.txtproject.Text, "Dia & Thickness:", this.txtdiathickness.Text },
        { "Site:", this.txtsite.Text, "Welder no:", this.txtweilderno.Text },
        { "Procedure:", this.txtprocdure.Text, "Line class:", this.txtlineclass.Text },
        { "Bevel Type:", this.txtweldconfuration.Text, "Weld Type/Process :", this.txtweildingprocess.Text }
            };

            int rows = columnItems.GetLength(0);
            XPen pen = new XPen(XColors.LightGray);
            XFont headingFont = new XFont("segoe UI", 12, XFontStyle.Bold);
            double headingHeight = gfx.MeasureString("JOB DETAILS", headingFont).Height + 4;
            double boxTopY = y;

            gfx.DrawRectangle(XPens.White, x, boxTopY, colWidth * 2 + 1, headingHeight);
            gfx.DrawString("JOB DETAILS", headingFont, XBrushes.Maroon,
                new XRect(x + 5, y, page.Width, headingHeight), XStringFormats.TopCenter);

            y += headingHeight;

            for (int i = 0; i < rows; i++)
            {
                string label1 = columnItems[i, 0];
                string value1 = columnItems[i, 1];
                string label2 = columnItems[i, 2];
                string value2 = columnItems[i, 3];

                var linesLabel1 = WrapText(label1, textfont, gfx, labelWidth);
                var linesValue1 = WrapText(value1, tableFont, gfx, valueWidth);
                var linesLabel2 = WrapText(label2, textfont, gfx, labelWidth);
                var linesValue2 = WrapText(value2, tableFont, gfx, valueWidth);

                int maxLines = new[] { linesLabel1.Count, linesValue1.Count, linesLabel2.Count, linesValue2.Count }.Max();
                double lineHeight = gfx.MeasureString("Ay", tableFont).Height;
                double cellHeight = Math.Max(rowHeightJob, maxLines * lineHeight + 4);

                double rowY = y;

                gfx.DrawRectangle(pen, x, rowY, colWidth, cellHeight);
                gfx.DrawRectangle(pen, x + colWidth, rowY, colWidth, cellHeight);
                gfx.DrawLine(pen, x + labelWidth + 2, rowY, x + labelWidth + 2, rowY + cellHeight);
                gfx.DrawLine(pen, x + colWidth + 10 + labelWidth + 2, rowY, x + colWidth + 10 + labelWidth + 2, rowY + cellHeight);

                for (int l = 0; l < maxLines; l++)
                {
                    if (l < linesLabel1.Count)
                        gfx.DrawString(linesLabel1[l], textfont, XBrushes.Black,
                            new XRect(x + 2, rowY + 2 + l * lineHeight, labelWidth, lineHeight), XStringFormats.TopLeft);
                    if (l < linesValue1.Count)
                        gfx.DrawString(linesValue1[l], tableFont, XBrushes.Black,
                            new XRect(x + labelWidth + 6, rowY + 2 + l * lineHeight, valueWidth, lineHeight), XStringFormats.TopLeft);

                    if (l < linesLabel2.Count)
                        gfx.DrawString(linesLabel2[l], textfont, XBrushes.Black,
                            new XRect(x + colWidth + 12, rowY + 2 + l * lineHeight, labelWidth, lineHeight), XStringFormats.TopLeft);
                    if (l < linesValue2.Count)
                        gfx.DrawString(linesValue2[l], tableFont, XBrushes.Black,
                            new XRect(x + colWidth + 12 + labelWidth + 4, rowY + 2 + l * lineHeight, valueWidth, lineHeight), XStringFormats.TopLeft);
                }

                y += cellHeight;
            }
            y += 10;

            // >>>>>>>>>>>>>> PROBE DETAILS TABLE <<<<<<<<<<<<<<<
            string[,] probeItems = new string[,]
            {
    { "Probe Model:", this.txtProbeModel.Text, "Frequency:", this.txtFrequency.Text },
    { "Wedge Model:", this.txtWedgeModel.Text, "Wedge Angle:", this.txtWedgeAngle.Text },
    { "Probe Aperture:", this.txtProbeAperture.Text, "", this.txtProbeAperture.Text }
            };

            int probeRows = probeItems.GetLength(0);
            double probeBoxTopY = y;

            // Heading
            gfx.DrawRectangle(XPens.White, x, probeBoxTopY, colWidth * 2 + 1, headingHeight);
            gfx.DrawString("PROBE DETAILS", headingFont, XBrushes.Maroon,
                new XRect(x + 5, y, page.Width, headingHeight), XStringFormats.TopCenter);

            y += headingHeight;

            for (int i = 0; i < probeRows; i++)
            {
                string label1 = probeItems[i, 0];
                string value1 = probeItems[i, 1];
                string label2 = probeItems[i, 2];
                string value2 = probeItems[i, 3];

                var linesLabel1 = WrapText(label1, textfont, gfx, labelWidth);
                var linesValue1 = WrapText(value1, tableFont, gfx, valueWidth);
                var linesLabel2 = WrapText(label2, textfont, gfx, labelWidth);
                var linesValue2 = WrapText(value2, tableFont, gfx, valueWidth);

                int maxLines = new[] { linesLabel1.Count, linesValue1.Count, linesLabel2.Count, linesValue2.Count }.Max();
                double lineHeight = gfx.MeasureString("Ay", tableFont).Height;
                double cellHeight = Math.Max(rowHeightJob, maxLines * lineHeight + 4);

                double rowY = y;

                // Draw outer rectangles
                gfx.DrawRectangle(pen, x, rowY, colWidth, cellHeight);
                gfx.DrawRectangle(pen, x + colWidth, rowY, colWidth, cellHeight);

                // Draw vertical dividers for labels/values
                gfx.DrawLine(pen, x + labelWidth + 2, rowY, x + labelWidth + 2, rowY + cellHeight);
                gfx.DrawLine(pen, x + colWidth + 10 + labelWidth + 2, rowY, x + colWidth + 10 + labelWidth + 2, rowY + cellHeight);

                // Draw wrapped text
                for (int l = 0; l < maxLines; l++)
                {
                    if (l < linesLabel1.Count)
                        gfx.DrawString(linesLabel1[l], textfont, XBrushes.Black,
                            new XRect(x + 2, rowY + 2 + l * lineHeight, labelWidth, lineHeight), XStringFormats.TopLeft);
                    if (l < linesValue1.Count)
                        gfx.DrawString(linesValue1[l], tableFont, XBrushes.Black,
                            new XRect(x + labelWidth + 6, rowY + 2 + l * lineHeight, valueWidth, lineHeight), XStringFormats.TopLeft);

                    if (l < linesLabel2.Count)
                        gfx.DrawString(linesLabel2[l], textfont, XBrushes.Black,
                            new XRect(x + colWidth + 12, rowY + 2 + l * lineHeight, labelWidth, lineHeight), XStringFormats.TopLeft);
                    if (l < linesValue2.Count)
                        gfx.DrawString(linesValue2[l], tableFont, XBrushes.Black,
                            new XRect(x + colWidth + 12 + labelWidth + 4, rowY + 2 + l * lineHeight, valueWidth, lineHeight), XStringFormats.TopLeft);
                }

                y += cellHeight;
            }

            y += 20; // spacing after table

            // >>>>>>>>>>>>>> SCAN PLAN DETAILS NOW STARTS HERE <<<<<<<<<<<<<<<
            string[] headers = {
    "Type", "Element quality", "1st Element", "Min Angle", "Max Angle", "Resolution", "Index Offset"
};
            XFont onefont = new XFont("Segoe UI", 8, XFontStyle.Bold);
            double tableWidth = page.Width - 2 * margin + 60;
            double startX = margin - 30;
            double rowHeight = 15;
            double labelColumnWidth = 130;
            int groupCount = scanData.Count;
            double valueColumnWidth = (tableWidth - labelColumnWidth) / groupCount;
            double currentY = y + 20;

            gfx.DrawString("SCAN PLAN DETAILS", headingFont, XBrushes.Maroon,
                new XRect(startX + 5, currentY - 3, tableWidth, rowHeight), XStringFormats.TopCenter);
            currentY += rowHeight;

            gfx.DrawRectangle(XPens.LightGray, XBrushes.Black, startX, currentY, tableWidth, rowHeight);
            gfx.DrawString("Focal Law", onefont, XBrushes.White,
                new XRect(startX + 5, currentY, labelColumnWidth, rowHeight), XStringFormats.TopCenter);

            for (int g = 0; g < groupCount; g++)
            {
                string groupTitle = $"Gr {g + 1}";
                gfx.DrawRectangle(XPens.LightGray, startX + labelColumnWidth + g * valueColumnWidth, currentY, valueColumnWidth, rowHeight);
                DrawStringWrapped(gfx, groupTitle, onefont, XBrushes.White,
                    new XRect(startX + labelColumnWidth + g * valueColumnWidth + 2, currentY + 2, valueColumnWidth - 4, rowHeight));
            }

            currentY += rowHeight;

            for (int i = 0; i < headers.Length; i++)
            {
                gfx.DrawRectangle(XPens.LightGray, startX, currentY, labelColumnWidth, rowHeight);
                DrawStringWrapped(gfx, headers[i], tableFont, XBrushes.Black,
                    new XRect(startX + 2, currentY + 2, labelColumnWidth - 4, rowHeight));

                for (int g = 0; g < groupCount; g++)
                {
                    string value = scanData[g][i];
                    gfx.DrawRectangle(XPens.LightGray, startX + labelColumnWidth + g * valueColumnWidth, currentY, valueColumnWidth, rowHeight);
                    DrawStringWrapped(gfx, value, tableFont, XBrushes.Black,
                        new XRect(startX + labelColumnWidth + g * valueColumnWidth + 2, currentY + 2, valueColumnWidth - 4, rowHeight));
                }

                currentY += rowHeight;
            }

            // >>>>>>>>>>>>>> OPTIONAL SECOND SCAN PLAN DETAILS <<<<<<<<<<<<<<<
            bool showSecondScanPlan = true; // <-- change to false if not needed

            if (showSecondScanPlan)
            {
                currentY += 30; // some gap before next sectiona

                gfx.DrawString("SCAN PLAN DETAILS", headingFont, XBrushes.Maroon,
                    new XRect(startX + 5, currentY - 3, tableWidth, rowHeight), XStringFormats.TopCenter);
                currentY += rowHeight;

                gfx.DrawRectangle(XPens.LightGray, XBrushes.Black, startX, currentY, tableWidth, rowHeight);
                gfx.DrawString("Focal Law", onefont, XBrushes.White,
                    new XRect(startX + 5, currentY, labelColumnWidth, rowHeight), XStringFormats.TopCenter);

                for (int g = 0; g < groupCount; g++)
                {
                    string groupTitle = $"Gr {g + 1}";
                    gfx.DrawRectangle(XPens.LightGray, startX + labelColumnWidth + g * valueColumnWidth, currentY, valueColumnWidth, rowHeight);
                    DrawStringWrapped(gfx, groupTitle, onefont, XBrushes.White,
                        new XRect(startX + labelColumnWidth + g * valueColumnWidth + 2, currentY + 2, valueColumnWidth - 4, rowHeight));
                }

                currentY += rowHeight;

                for (int i = 0; i < headers.Length; i++)
                {
                    gfx.DrawRectangle(XPens.LightGray, startX, currentY, labelColumnWidth, rowHeight);
                    DrawStringWrapped(gfx, headers[i], tableFont, XBrushes.Black,
                        new XRect(startX + 2, currentY + 2, labelColumnWidth - 4, rowHeight));

                    for (int g = 0; g < groupCount; g++)
                    {
                        string value = scanData[g][i]; // ✅ use same data
                        gfx.DrawRectangle(XPens.LightGray, startX + labelColumnWidth + g * valueColumnWidth, currentY, valueColumnWidth, rowHeight);
                        DrawStringWrapped(gfx, value, tableFont, XBrushes.Black,
                            new XRect(startX + labelColumnWidth + g * valueColumnWidth + 2, currentY + 2, valueColumnWidth - 4, rowHeight));
                    }

                    currentY += rowHeight;
                }
            }

            return currentY + 50;

        }

        private List<string> WrapText(string text, XFont font, XGraphics gfx, double maxWidth)
        {
            List<string> lines = new List<string>();
            if (string.IsNullOrEmpty(text)) return lines;

            string currentLine = "";
            foreach (char c in text)
            {
                string testLine = currentLine + c;
                double width = gfx.MeasureString(testLine, font).Width;

                if (width <= maxWidth)
                {
                    currentLine = testLine;
                }
                else
                {
                    if (!string.IsNullOrEmpty(currentLine))
                        lines.Add(currentLine);
                    currentLine = c.ToString();
                }
            }

            if (!string.IsNullOrEmpty(currentLine))
                lines.Add(currentLine);

            return lines;
        }

        private void DrawStringWrapped(XGraphics gfx, string text, XFont font, XBrush brush, XRect rect)
        {
            XTextFormatter tf = new XTextFormatter(gfx);
            tf.Alignment = XParagraphAlignment.Center;
            tf.DrawString(text, font, brush, rect);
        }

        //inspection table function
        private double DrawInspectionResultTable(XGraphics gfx, PdfPage page, double margin, double y, XFont cellFont, string[,] data, string[] columnHeaders)
        {

            // Independent control
            double leftEdgeShift = -30;         // Move left edge of table (negative = more left)
            double rightEdgeShift = 30;         // Move right edge of table (positive = wider right side)
            //double commentBoxWidthAdjust = -18; // Shrink comment box if needed
            XFont onefont = new XFont("segoe UI", 8, XFontStyle.Bold);
            //XBrush customBrush = new XSolidBrush(XColor.FromArgb(0, 155, 84,86));

            double tableOffset = 10; //  You can change this to move table down
            y += tableOffset;


            int cols = columnHeaders.Length;
            int rows = data.GetLength(0);

            double baseStartX = margin;
            double baseTableWidth = page.Width - 2 * margin;

            double tableStartX = baseStartX + leftEdgeShift;
            double tableWidth = baseTableWidth - leftEdgeShift + rightEdgeShift;

            // 1. Draw title
            XFont titleFont = new XFont("segoe UI", 12, XFontStyle.Bold);
            gfx.DrawRectangle(XPens.White, tableStartX, y, tableWidth, 25);
            gfx.DrawString("INSPECTION RESULT DETAILS", titleFont, XBrushes.Maroon,
                new XRect(tableStartX + 5, y + 2, tableWidth, 25), XStringFormats.TopCenter);

            y += 24;


            double[] colPercents1 = {
    0.09, 0.09, 0.09, 0.09, 0.08, 0.08, 0.08,
    0.08, 0.08, 0.08, 0.08, 0.08
};

            double[] colPercents2 = {
    0.08, 0.08, 0.09, 0.07, 0.06, 0.07, 0.07,
    0.08, 0.08, 0.08, 0.08, 0.08, 0.08
};

            // For 12 columns (when "Index Offset" is removed)
            double[] colPercents3 = {
    0.09, 0.09, 0.09, 0.09, 0.08, 0.08, 0.08,
    0.08, 0.08, 0.08, 0.08, 0.08
};

            double[] colPercents;

            // match based on number of headers
            if (columnHeaders.Length == colPercents1.Length)
            {
                colPercents = new double[colPercents1.Length];
                for (int i = 0; i < colPercents1.Length; i++)
                    colPercents[i] = colPercents1[i];
            }
            else if (columnHeaders.Length == colPercents2.Length)
            {
                colPercents = new double[colPercents2.Length];
                for (int i = 0; i < colPercents2.Length; i++)
                    colPercents[i] = colPercents2[i];
            }
            else if (columnHeaders.Length == colPercents3.Length)
            {
                colPercents = new double[colPercents3.Length];
                for (int i = 0; i < colPercents3.Length; i++)
                    colPercents[i] = colPercents3[i];
            }
            else
            {
                // fallback: distribute evenly if column count doesn’t match
                colPercents = Enumerable.Repeat(1.0 / columnHeaders.Length, columnHeaders.Length).ToArray();
            }


            // 2. Calculate column widths

            double[] colWidths = new double[colPercents.Length];
            for (int i = 0; i < colPercents.Length; i++)
                colWidths[i] = colPercents[i] * tableWidth;

            // 3. Draw header row
            double cellHeight = 25;
            double x = tableStartX;
            //XBrush customBrushinside = new XSolidBrush(XColor.FromArgb(75, 75, 75)); // dark grey
            for (int i = 0; i < cols; i++)
            {
               

                gfx.DrawRectangle(XPens.LightGray, XBrushes.Black, x, y, colWidths[i], cellHeight);
                var tf = new XTextFormatter(gfx);
                tf.Alignment = XParagraphAlignment.Center;
                tf.DrawString(columnHeaders[i], onefont, XBrushes.White,
                    new XRect(x + 2, y + 4, colWidths[i] - 4, cellHeight), XStringFormats.TopLeft);
                x += colWidths[i];
            }
            y += cellHeight;

            // 4. Draw data rows
            for (int row = 0; row < rows; row++)
            {
                x = tableStartX;
                for (int col = 0; col < cols; col++)
                {
                    gfx.DrawRectangle(XPens.LightGray, x, y, colWidths[col], cellHeight);
                    var tf = new XTextFormatter(gfx);
                    tf.Alignment = XParagraphAlignment.Center;
                    tf.DrawString(data[row, col], cellFont,XBrushes.Black,
                        new XRect(x + 2, y + 4, colWidths[col] - 4, cellHeight), XStringFormats.TopLeft);
                    x += colWidths[col];
                }
                y += cellHeight;
            }
            return y;  // Return updated Y after comments
        }

        //comment box function
        private double DrawCommentBox(XGraphics gfx, PdfPage page, double margin, double y, out bool didFit)

        {
            string dimensionNote = "All dimensions are in mm.";

            string[,] table = new string[,]
            {
        { "Legend:", "LOF-Lack of Fusion; LOSWF - Lack of Sidewall Fusion; LORF - Lack of Root Fusion; LOP - Lack of Penetration; CR - Crack; RC - Root Crack; TC - Toe Crack CP - Cluster Porosity; POR - Porosity; TI - Tungsten Inclusion; SI - Slag Inclusion; UC-Undercut." },
        { " "," Scan -  Scan position at maximum amplitude,    S(M-R) - Scan length, U(M-R) - Depth,    I(M-R) - Index offset,   Ang - Angle,    VPA -  Variable Path Amplitude" }, // NEW row after Legend
        { "Sizing/Height(DB) :", "" }, // Sizing row
        { "Comments / Remarks:", this.txtremarks.Text },
        { "Limitations / Restrictions:", this.txtlimitations.Text }
            };

            XFont labelFont = new XFont("segoe UI", 9, XFontStyle.Bold);
            XFont valueFont = new XFont("segoe UI", 9, XFontStyle.Regular);

            double leftEdgeShift = -30;
            double rightEdgeShift = 30;
            double commentBoxX = margin + leftEdgeShift;
            double commentBoxWidth = page.Width - 2 * margin + rightEdgeShift - leftEdgeShift;
            double textAreaWidth = commentBoxWidth - 10;

            double lineHeight = valueFont.GetHeight();
            double totalHeight = lineHeight + 10; // dimensionNote
            double scanYOffset = -10; // move Scan info row upwards

            // Calculate total height
            for (int i = 0; i < table.GetLength(0); i++)
            {
                if (i == 2) // Sizing row
                {
                    totalHeight += lineHeight + 10;
                }
                else
                {
                    string label = table[i, 0];
                    string value = table[i, 1];
                    var wrappedLines = WrapText(value, valueFont, gfx, textAreaWidth);
                    totalHeight += gfx.MeasureString(label, labelFont).Height;
                    totalHeight += wrappedLines.Count * lineHeight + 10;
                }
            }

            double availableHeight = page.Height - margin - 100;
            if (y + totalHeight > availableHeight)
            {
                didFit = false;
                return y;
            }

            // Dimension note
            gfx.DrawString(dimensionNote, valueFont, XBrushes.Black,
                new XRect(commentBoxX + 5, y + 5, textAreaWidth, lineHeight),
                XStringFormats.TopRight);

            double currentY = y + 5 + lineHeight + 10;

            for (int i = 0; i < table.GetLength(0); i++)
            {
                if (i == 2) // Sizing row
                {
                    string labelHeightText = "Sizing Height(DB):";
                    string valueHeightText = this.txtScan.Text;
                    string labelLengthText = "Length(DB):";
                    string valueLengthText = this.txtheight.Text;

                    double labelWidth = textAreaWidth * 0.2;
                    double valueWidth = textAreaWidth * 0.3;
                    double spacing = 20;

                    // Height
                    gfx.DrawString(labelHeightText, labelFont, XBrushes.Black,
                        new XRect(commentBoxX + 5, currentY, labelWidth, lineHeight), XStringFormats.TopLeft);
                    gfx.DrawString(valueHeightText, valueFont, XBrushes.Black,
                        new XRect(commentBoxX -20 + labelWidth + 2, currentY, valueWidth, lineHeight), XStringFormats.TopLeft);

                    // Length
                    gfx.DrawString(labelLengthText, labelFont, XBrushes.Black,
                        new XRect(commentBoxX - 100 + labelWidth + valueWidth + spacing, currentY, labelWidth, lineHeight), XStringFormats.TopLeft);
                    gfx.DrawString(valueLengthText, valueFont, XBrushes.Black,
                        new XRect(commentBoxX - 150 + 2 * labelWidth + valueWidth + spacing, currentY, valueWidth, lineHeight), XStringFormats.TopLeft);

                    currentY += lineHeight + 10;

                    // Horizontal line after Sizing
                    gfx.DrawLine(XPens.LightGray, commentBoxX, currentY, commentBoxX + commentBoxWidth, currentY);
                    currentY += 5;
                }
                else
                {
                    string label = table[i, 0];
                    string value = table[i, 1];

                    double labelHeight = gfx.MeasureString(label, labelFont).Height;

                    // Apply offset only to Scan row (i=1)
                    double offset = (i == 1) ? scanYOffset : 0;

                    gfx.DrawString(label, labelFont, XBrushes.Black,
                        new XRect(commentBoxX + 5, currentY + offset, textAreaWidth, labelHeight), XStringFormats.TopLeft);
                    currentY += labelHeight + offset;   

                    var wrappedLines = WrapText(value, valueFont, gfx, textAreaWidth);
                    foreach (var line in wrappedLines)
                    {
                        gfx.DrawString(line, valueFont, XBrushes.Black,
                            new XRect(commentBoxX + 5, currentY + offset, textAreaWidth, lineHeight), XStringFormats.TopLeft);
                        currentY += lineHeight;
                    }

                    currentY += 10;

                    // Draw horizontal lines
                    if (i == 1 || (i > 2 && i < table.GetLength(0) - 1))
                    {
                        gfx.DrawLine(XPens.LightGray, commentBoxX, currentY + offset, commentBoxX + commentBoxWidth, currentY + offset);
                        currentY += 5;
                    }
                }
            }   

            // Final horizontal line after Limitations
            currentY += 5;
            gfx.DrawLine(XPens.LightGray, commentBoxX, currentY, commentBoxX + commentBoxWidth, currentY);

            didFit = true;
            return y + totalHeight + 10;
        }

        //image function

        private void DrawImagesOnCurrentPage(XGraphics gfx, PdfPage page,double margin, ref double y, string[] imageFiles, ref int currentIndex, ref int figureCounter)
        {
           
            bool useFirstLayout = true; //True for first layout and False for second layout

            double spacing = useFirstLayout ? 10 : 75;
            double availableHeight = page.Height - margin - 100;

            // -------- SECOND LAYOUT DATA --------
            List<(string, string, string, string)> captions = null;

            //if (!useFirstLayout && File.Exists(@"D:\txtfiles\captions.txt")) 
            //{
            //    captions = new List<(string, string, string, string)>();
            //    var lines = File.ReadAllLines(@"D:\txtfiles\captions.txt");

            //    for (int i = 0; i + 3 < lines.Length; i += 4)
            //        captions.Add((lines[i], lines[i + 1], lines[i + 2], lines[i + 3]));
            //}

           
       
            while (currentIndex < imageFiles.Length)
            {
                
                // ====== FIRST LAYOUT ======
              
                if (useFirstLayout)
                {
                    double imageWidth;
                    double imageHeight;

                    if (currentIndex == 0)
                    {
                        imageWidth = 500;
                        imageHeight = 380;
                    }
                    else if (currentIndex == 1)
                    {
                        imageWidth = 500;
                        imageHeight = 230;
                    }
                    else if (currentIndex == 2)
                    {
                        imageWidth = 500;
                        imageHeight = 350;
                    }
                    else if (currentIndex == 3)
                    {
                        imageWidth = 500;
                        imageHeight = 230;
                    }
                    else if (currentIndex == 4)
                    {
                        imageWidth = 230;
                        imageHeight = 170;
                    }
                    else
                    {
                        imageWidth = 500;
                        imageHeight = 170;
                    }

                    if (y + imageHeight + spacing > availableHeight)
                        break;

                    try
                    {
                        XImage img = XImage.FromFile(imageFiles[currentIndex]);
                        double xOffset = margin;

                        // ----- 3DVisualizer -----
                        if (currentIndex == 4)
                        {
                            xOffset = (page.Width - imageWidth) / 2;
                            gfx.DrawImage(img, xOffset, y, imageWidth, imageHeight);

                            gfx.DrawString("3DVisualizer", new XFont("Segoe UI", 9, XFontStyle.Bold), XBrushes.Maroon,
                                new XRect(xOffset, y + imageHeight - 200, imageWidth, 20),XStringFormats.TopCenter);

                            y += imageHeight + spacing + 20;
                            currentIndex++;
                            continue;
                        }

                        // ----- Image 0 -----
                        if (currentIndex == 0)
                        {
                            gfx.DrawImage(img, margin, y, imageWidth, imageHeight);
                            gfx.DrawString( "Weld Width with Indications Plot (Index Offset vs Scan Length)", new XFont("Segoe UI", 9, XFontStyle.Bold), XBrushes.Maroon,
                                new XRect(margin, y - 10, imageWidth, 20), XStringFormats.TopCenter);
                        }
                        // ----- Image 1 -----
                        else if (currentIndex == 1)
                        {
                            gfx.DrawImage(img, margin, y, imageWidth, imageHeight);
                            gfx.DrawString( "Weld Width with Indications Plot (Index Offset vs Scan Length)", new XFont("Segoe UI", 9, XFontStyle.Bold), XBrushes.Maroon,
                                new XRect(margin, y - 10, imageWidth, 20), XStringFormats.TopCenter);
                        }
                        // ----- Image 2 -----
                        else if (currentIndex == 2)
                        {
                            gfx.DrawImage(img, margin, y, imageWidth, imageHeight);
                            gfx.DrawString( "Depth Indication Plot(Dept vs Scan length)", new XFont("Segoe UI", 9, XFontStyle.Bold), XBrushes.Maroon,
                                new XRect(margin, y - 10, imageWidth, 20), XStringFormats.TopCenter);
                        }
                        // ----- Image 3 -----
                        else if (currentIndex == 3)
                        {
                            gfx.DrawImage(img, margin, y, imageWidth, imageHeight);
                            gfx.DrawString( "Depth Indication Plot(Dept vs Scan length)", new XFont("Segoe UI", 9, XFontStyle.Bold), XBrushes.Maroon,
                                new XRect(margin, y - 10, imageWidth, 20), XStringFormats.TopCenter);
                        }
                        // ----- Figures -----
                        else
                        {
                            xOffset = (page.Width - imageWidth) / 2;
                            gfx.DrawImage(img, xOffset, y, imageWidth, imageHeight);

                            gfx.DrawString($"Figure {figureCounter++}", new XFont("Segoe UI", 9, XFontStyle.Bold), XBrushes.Maroon,
                                new XRect(xOffset, y + imageHeight + 5, imageWidth, 20), XStringFormats.TopCenter);
                        }

                        y += imageHeight + spacing + 20;
                    }
                    catch
                    {
                        y += 170 + spacing;
                    }

                    currentIndex++;
                }
                
                // ====== SECOND LAYOUT ========
               
                else
                {
                    try
                    {
                        using (XImage img = XImage.FromFile(imageFiles[currentIndex]))
                        {
                            double imgW = img.PixelWidth;
                            double imgH = img.PixelHeight;

                            double maxWidth = page.Width - (2 * margin);
                            if (imgW > maxWidth)
                            {
                                double scale = maxWidth / imgW;
                                imgW *= scale;
                                imgH *= scale;
                            }

                            if (y + imgH + 200 > availableHeight)
                                break;

                            double x = (page.Width - imgW) / 2;
                            double captionY = y - 10;

                            var cap = currentIndex < captions.Count
                                ? captions[currentIndex]
                                : ("", "", "", "");

                            XFont font = new XFont("Segoe UI", 9, XFontStyle.Bold);

                            gfx.DrawString($"Indication {figureCounter++}", font, XBrushes.Maroon,
                                new XRect(x - 230, captionY, imgW, 20), XStringFormats.TopCenter);

                            gfx.DrawString("Type: " + cap.Item1, font, XBrushes.Maroon,
                                new XRect(x - 100, captionY, imgW, 20), XStringFormats.TopCenter);

                            gfx.DrawString(cap.Item2, font, XBrushes.Maroon,
                                new XRect(x + 10, captionY, imgW, 20), XStringFormats.TopCenter);

                            gfx.DrawString("Scan: " + cap.Item3, font, XBrushes.Maroon,
                                new XRect(x + 100, captionY, imgW, 20), XStringFormats.TopCenter);

                            gfx.DrawString("Angle/VPA: " + cap.Item4, font, XBrushes.Maroon,
                                new XRect(x + 170, captionY, imgW, 20), XStringFormats.TopCenter);

                            gfx.DrawImage(img, x, y, imgW, imgH);

                            y += imgH + spacing + 20;
                        }
                    }
                    catch
                    {
                        y += 180;
                    }

                    currentIndex++;
                }
            }
        }


        //image function



        //footer function
        private void DrawFooter(XGraphics gfx, PdfPage page, double margin, int pageNumber)
        {
            double leftEdgeShift = -30;
            double rightEdgeShift = 90;

            //XFont footerFont = new XFont("segoe UI", 8, XFontStyle.Regular);
            XFont labelFont = new XFont("segoe UI", 9, XFontStyle.Bold);
            XFont valueFont = new XFont("segoe UI", 9, XFontStyle.Regular);

            double footerHeight = 50;
            double y = page.Height - footerHeight - margin - 20;

            double tableWidth = page.Width - 2 * margin + leftEdgeShift + rightEdgeShift;
            double cellHeightHeader = 25;

            double[] columnWidths = {  tableWidth * 0.28,tableWidth * 0.28,tableWidth * 0.25, tableWidth * 0.19};

            string[] headers = { "TECHNICIAN NAME", "REVIEWED & APPROVED BY", "CONTRACTOR", "DATE" };
            string[] bodyTexts = {this.txtInspectedby.Text,this.txtreviewd.Text,"SIGMA INSPECTION SERVICES","10.01.2025"};

            // --- Header Row ---
            double x = margin + leftEdgeShift;
            for (int i = 0; i < headers.Length; i++)
            {
                double colWidth = columnWidths[i];
                gfx.DrawRectangle(XPens.LightGray, XBrushes.Black, x, y, colWidth, cellHeightHeader);
                gfx.DrawString(headers[i], labelFont, XBrushes.White, new XRect(x, y, colWidth, cellHeightHeader), XStringFormats.Center);
                x += colWidth;
            }

            y += cellHeightHeader;
            x = margin + leftEdgeShift;

            // --- Calculate Required Row Heights ---
            double[] contentHeights = new double[headers.Length];
            double imageHeight = 0;
            double lineHeight = valueFont.GetHeight();

            for (int i = 0; i < headers.Length; i++)
            {
                double colWidth = columnWidths[i];
                List<string> lines = WrapText(bodyTexts[i], valueFont, gfx, colWidth - 6);

                double textHeight = lines.Count * lineHeight + 5;

                if (i == 0 || i == 1)
                {
                    imageHeight = (lineHeight * 3); // approx image height
                    contentHeights[i] = imageHeight + textHeight + 10;
                }
                else
                {
                    contentHeights[i] = textHeight + 10;
                }
            }

            // Determine tallest column
            double cellHeightBody = contentHeights.Max();

            // --- Draw Body Row ---

            x = margin + leftEdgeShift;

            for (int i = 0; i < headers.Length; i++)
            {
                double colWidth = columnWidths[i];
                gfx.DrawRectangle(XPens.LightGray, x, y, colWidth, cellHeightBody);

                if (i == 0 || i == 1) // Image + Wrapped Text
                {
                    string signaturePath = "D:\\images\\SIGN.png";
                    double sigHeight = imageHeight;
                    if (File.Exists(signaturePath))
                    {
                        XImage sig = XImage.FromFile(signaturePath);
                        gfx.DrawImage(sig, x + 5, y + 5, colWidth - 10, sigHeight);
                    }

                    List<string> lines = WrapText(bodyTexts[i], valueFont, gfx, colWidth - 6);
                    double textY = y + 5 + sigHeight + 2;

                    foreach (var line in lines)
                    {
                        gfx.DrawString(line, valueFont, XBrushes.Black, new XRect(x + 3, textY, colWidth - 6, lineHeight), XStringFormats.TopLeft);
                        textY += lineHeight;
                    }
                }
                else // Text only
                {
                    List<string> lines = WrapText(bodyTexts[i], valueFont, gfx, colWidth - 6);
                    double textY = y + 5;

                    foreach (var line in lines)
                    {
                        gfx.DrawString(line, valueFont, XBrushes.Black, new XRect(x + 3, textY, colWidth - 6, lineHeight), XStringFormats.TopLeft);
                        textY += lineHeight;
                    }
                }

                x += colWidth;
            }
        }

      //page number function
        private void DrawPageNumberOnly(XGraphics gfx, PdfPage page, double margin, int pageNumber)
        {
            XFont footerFont = new XFont("segoe UI", 8, XFontStyle.Bold);
            double bottomY = page.Height - margin;

            gfx.DrawString($"Page {pageNumber}", footerFont, XBrushes.Black,
                new XRect(margin, bottomY + 20, page.Width - 2 * margin, 10), XStringFormats.BottomCenter);
        }


        //page border function
        private void DrawPageBorderOnly(XGraphics gfx, PdfPage page)
        {
            // Set the fixed margin inside the function
            double margin = 10;  // Change this value as needed

            // Get page dimensions
            double pageWidth = page.Width;
            double pageHeight = page.Height;

            // Calculate the rectangle dimensions using the fixed margin
            double x = margin;
            double y = margin;
            double width = pageWidth - 2 * margin;
            double height = pageHeight - 2 * margin;

            // Create a pen for the border (gray, 1 point thick)
            XPen borderPen = new XPen(XColors.LightGray);

            // Draw the rectangle (border)
            gfx.DrawRectangle(borderPen, x, y, width, height);
        }


        private string selectedImagePath; // global variable
        private void UploadBox_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
            dlg.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif";
            if (dlg.ShowDialog() == true)
            {
                // Load image safely so file is not locked
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(dlg.FileName);
                bitmap.EndInit();

                MyImage.Source = bitmap;
                selectedImagePath = dlg.FileName; // store path for PDF
                PlaceholderText.Visibility = Visibility.Collapsed;
            }
        }
                                                                                                                                                                                                                
        private void btnSetData_Click2(object sender, RoutedEventArgs e)
        {
            string filePath = "D:\\workplace\\data\\sigmaNDT data.txt";   // <-- You can use OpenFileDialog here if needed

            if (File.Exists(filePath))
            {
                var lines = File.ReadAllLines(filePath);
                ScanRow1.Clear();// Clear old data if any
                foreach (var line in lines)
                {
                    var parts = line.Split(' ');

                    if (parts.Length >= 7)
                    {
                        ScanRow1.Add(new ScanRow
                        {
                            Type = parts[0],
                            ElementQTY = parts[1],
                            Element = parts[2],
                            MinAngle = parts[3],    
                            MaxAngle = parts[4],
                            Resolution = parts[5],
                            IndexOffset = parts[6]

                        });
                    }
                }

            }
            else
            {
                MessageBox.Show("File not exist!!!");
            }

        }
    }
}
