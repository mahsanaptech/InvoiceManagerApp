using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Windows.Forms;
using System.Xml.Linq;
using Font = iTextSharp.text.Font;
using DrawingRectangle = System.Drawing.Rectangle;
using PdfRectangle = iTextSharp.text.Rectangle;

namespace InvoiceManagerApp
{
    public partial class Form1 : Form
    {
        // Invoice Item class
        public class InvoiceItem
        {
            public string Description { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal Total => Quantity * UnitPrice;
        }

        private List<InvoiceItem> invoiceItems;
        private int invoiceCounter = 1;

        public Form1()
        {
            InitializeComponent();
            invoiceItems = new List<InvoiceItem>();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Set default values
            textBoxInvoiceNo.Text = $"INV-{DateTime.Now:yyyyMMdd}-{invoiceCounter:D3}";
            dateTimePickerInvoiceDate.Value = DateTime.Now;
            dateTimePickerDueDate.Value = DateTime.Now.AddDays(30);
            comboBoxTerms.SelectedIndex = 0;

            // Initialize DataGridView
            dataGridViewItems.AutoGenerateColumns = false;
            UpdateDataGridView();
        }

        private void buttonAddItem_Click(object sender, EventArgs e)
        {
            if (ValidateItemInput())
            {
                var item = new InvoiceItem
                {
                    Description = textBoxDescription.Text,
                    Quantity = int.Parse(textBoxQty.Text),
                    UnitPrice = decimal.Parse(textBoxPrice.Text)
                };

                invoiceItems.Add(item);
                UpdateDataGridView();
                ClearItemFields();
                CalculateTotal();
            }
        }

        private bool ValidateItemInput()
        {
            if (string.IsNullOrWhiteSpace(textBoxDescription.Text))
            {
                MessageBox.Show("Please enter item description.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxDescription.Focus();
                return false;
            }

            if (!int.TryParse(textBoxQty.Text, out int qty) || qty <= 0)
            {
                MessageBox.Show("Please enter a valid quantity greater than 0.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxQty.Focus();
                return false;
            }

            if (!decimal.TryParse(textBoxPrice.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Please enter a valid unit price greater than 0.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxPrice.Focus();
                return false;
            }

            return true;
        }

        private void ClearItemFields()
        {
            textBoxDescription.Clear();
            textBoxQty.Clear();
            textBoxPrice.Clear();
            textBoxDescription.Focus();
        }

        private void UpdateDataGridView()
        {
            dataGridViewItems.DataSource = null;
            dataGridViewItems.DataSource = invoiceItems;
            dataGridViewItems.Refresh();
        }

        private void CalculateTotal()
        {
            decimal total = invoiceItems.Sum(item => item.Total);
            textBoxTotal.Text = total.ToString("C2", CultureInfo.CurrentCulture);
        }

        private void buttonDeleteItem_Click(object sender, EventArgs e)
        {
            if (dataGridViewItems.SelectedRows.Count > 0)
            {
                int selectedIndex = dataGridViewItems.SelectedRows[0].Index;
                if (selectedIndex < invoiceItems.Count)
                {
                    invoiceItems.RemoveAt(selectedIndex);
                    UpdateDataGridView();
                    CalculateTotal();
                }
            }
            else
            {
                MessageBox.Show("Please select an item to delete.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void buttonClearForm_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to clear the entire invoice?", "Clear Invoice",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                invoiceCounter++;
                textBoxInvoiceNo.Text = $"INV-{DateTime.Now:yyyyMMdd}-{invoiceCounter:D3}";
                dateTimePickerInvoiceDate.Value = DateTime.Now;
                dateTimePickerDueDate.Value = DateTime.Now.AddDays(30);
                textBoxClientName.Clear();
                textBoxClientAddress.Clear();
                textBoxClientEmail.Clear();
                textBoxClientPhone.Clear();
                comboBoxTerms.SelectedIndex = 0;

                invoiceItems.Clear();
                UpdateDataGridView();
                ClearItemFields();
                CalculateTotal();
            }
        }

        private void buttonGeneratePDF_Click(object sender, EventArgs e)
        {
            if (ValidateInvoice())
            {
                try
                {
                    SaveFileDialog saveDialog = new SaveFileDialog
                    {
                        Filter = "PDF Files|*.pdf",
                        FileName = textBoxInvoiceNo.Text + ".pdf",
                        Title = "Save Invoice PDF"
                    };

                    if (saveDialog.ShowDialog() == DialogResult.OK)
                    {
                        CreatePDFInvoice(saveDialog.FileName);
                        MessageBox.Show($"Invoice PDF generated successfully!\n\nSaved to: {saveDialog.FileName}",
                            "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error generating PDF: {ex.Message}", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private bool ValidateInvoice()
        {
            if (string.IsNullOrWhiteSpace(textBoxClientName.Text))
            {
                MessageBox.Show("Please enter client name.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBoxClientName.Focus();
                return false;
            }

            if (invoiceItems.Count == 0)
            {
                MessageBox.Show("Please add at least one item to the invoice.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        // Fix: Add explicit namespace for Document to resolve ambiguity
        private void CreatePDFInvoice(string filePath)
        {
            // Create document
            iTextSharp.text.Document document = new iTextSharp.text.Document(PageSize.A4, 40, 40, 60, 40);
            PdfWriter writer = PdfWriter.GetInstance(document, new FileStream(filePath, FileMode.Create));
            document.Open();

            // Add company header
            AddCompanyHeader(document);

            // Add invoice details
            AddInvoiceDetails(document);

            // Add client details
            AddClientDetails(document);

            // Add items table
            AddItemsTable(document);

            // Add totals
            AddTotals(document);

            // Add terms and conditions
            AddTermsAndConditions(document);

            // Add footer
            AddFooter(document);

            document.Close();
        }

        // Fix: Add explicit namespace for Document parameter in all related methods
        private void AddCompanyHeader(iTextSharp.text.Document document)
        {
            // Company header with blue background
            PdfPTable headerTable = new PdfPTable(1);
            headerTable.WidthPercentage = 100;
            headerTable.DefaultCell.BackgroundColor = new BaseColor(41, 128, 185);
            headerTable.DefaultCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
            headerTable.DefaultCell.HorizontalAlignment = Element.ALIGN_CENTER;
            headerTable.DefaultCell.VerticalAlignment = Element.ALIGN_MIDDLE;
            headerTable.DefaultCell.Padding = 20;

            Font titleFont = FontFactory.GetFont("Arial", 24, iTextSharp.text.Font.BOLD, BaseColor.WHITE);
            Paragraph title = new Paragraph("INVOICE", titleFont);
            title.Alignment = Element.ALIGN_CENTER;

            Font companyFont = FontFactory.GetFont("Arial", 14, iTextSharp.text.Font.BOLD, BaseColor.WHITE);
            Paragraph company = new Paragraph("Global Business Solutions Inc.", companyFont);
            company.Alignment = Element.ALIGN_CENTER;

            Font addressFont = FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.NORMAL, BaseColor.WHITE);
            Paragraph address = new Paragraph("123 Business Street, New York, NY 10001\nPhone: (555) 123-4567 | Email: info@globalbusiness.com", addressFont);
            address.Alignment = Element.ALIGN_CENTER;

            headerTable.AddCell(title);
            headerTable.AddCell(company);
            headerTable.AddCell(address);

            document.Add(headerTable);
            document.Add(new Paragraph("\n"));
        }

        private void AddInvoiceDetails(iTextSharp.text.Document document)
        {
            PdfPTable detailsTable = new PdfPTable(2);
            detailsTable.WidthPercentage = 100;
            detailsTable.SetWidths(new float[] { 1, 1 });

            // Invoice number
            PdfPCell invoiceNoLabel = new PdfPCell(new Phrase("Invoice Number:", FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.BOLD)));
            invoiceNoLabel.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(invoiceNoLabel);

            PdfPCell invoiceNoValue = new PdfPCell(new Phrase(textBoxInvoiceNo.Text, FontFactory.GetFont("Arial", 10)));
            invoiceNoValue.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(invoiceNoValue);

            // Invoice date
            PdfPCell dateLabel = new PdfPCell(new Phrase("Invoice Date:", FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.BOLD)));
            dateLabel.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(dateLabel);

            PdfPCell dateValue = new PdfPCell(new Phrase(dateTimePickerInvoiceDate.Value.ToString("dd/MM/yyyy"), FontFactory.GetFont("Arial", 10)));
            dateValue.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(dateValue);

            // Due date
            PdfPCell dueDateLabel = new PdfPCell(new Phrase("Due Date:", FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.BOLD)));
            dueDateLabel.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(dueDateLabel);

            PdfPCell dueDateValue = new PdfPCell(new Phrase(dateTimePickerDueDate.Value.ToString("dd/MM/yyyy"), FontFactory.GetFont("Arial", 10)));
            dueDateValue.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(dueDateValue);

            // Terms
            PdfPCell termsLabel = new PdfPCell(new Phrase("Payment Terms:", FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.BOLD)));
            termsLabel.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(termsLabel);

            PdfPCell termsValue = new PdfPCell(new Phrase(comboBoxTerms.SelectedItem?.ToString() ?? "Due on Receipt", FontFactory.GetFont("Arial", 10)));
            termsValue.Border = PdfRectangle.NO_BORDER;
            detailsTable.AddCell(termsValue);

            document.Add(detailsTable);
            document.Add(new Paragraph("\n"));
        }

        private void AddClientDetails(iTextSharp.text.Document document)
        {
            PdfPTable clientTable = new PdfPTable(1);
            clientTable.WidthPercentage = 100;
            clientTable.DefaultCell.Border = PdfRectangle.NO_BORDER;
            clientTable.DefaultCell.Padding = 5;

            // Client header
            PdfPCell clientHeader = new PdfPCell(new Phrase("BILL TO:", FontFactory.GetFont("Arial", 11, iTextSharp.text.Font.BOLD)));
            clientHeader.BackgroundColor = new BaseColor(240, 240, 240);
            clientHeader.Border = PdfRectangle.NO_BORDER;
            clientHeader.Padding = 8;
            clientTable.AddCell(clientHeader);

            // Client details
            clientTable.AddCell(new Phrase(textBoxClientName.Text, FontFactory.GetFont("Arial", 10)));
            clientTable.AddCell(new Phrase(textBoxClientAddress.Text, FontFactory.GetFont("Arial", 10)));
            clientTable.AddCell(new Phrase("Email: " + textBoxClientEmail.Text, FontFactory.GetFont("Arial", 10)));
            clientTable.AddCell(new Phrase("Phone: " + textBoxClientPhone.Text, FontFactory.GetFont("Arial", 10)));

            document.Add(clientTable);
            document.Add(new Paragraph("\n\n"));
        }

        private void AddItemsTable(iTextSharp.text.Document document)
        {
            PdfPTable itemsTable = new PdfPTable(4);
            itemsTable.WidthPercentage = 100;
            itemsTable.SetWidths(new float[] { 5, 1, 2, 2 });

            // Table headers
            string[] headers = { "Description", "Quantity", "Unit Price", "Total" };
            foreach (string header in headers)
            {
                PdfPCell cell = new PdfPCell(new Phrase(header, FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.BOLD)));
                cell.BackgroundColor = new BaseColor(41, 128, 185);
                cell.HorizontalAlignment = Element.ALIGN_CENTER;
                cell.Padding = 8;
                cell.BorderColor = BaseColor.WHITE;
                itemsTable.AddCell(cell);
            }

            // Table rows
            decimal grandTotal = 0;
            foreach (var item in invoiceItems)
            {
                itemsTable.AddCell(new PdfPCell(new Phrase(item.Description, FontFactory.GetFont("Arial", 10))));
                itemsTable.AddCell(new PdfPCell(new Phrase(item.Quantity.ToString(), FontFactory.GetFont("Arial", 10))));
                itemsTable.AddCell(new PdfPCell(new Phrase(item.UnitPrice.ToString("C2"), FontFactory.GetFont("Arial", 10))));
                itemsTable.AddCell(new PdfPCell(new Phrase(item.Total.ToString("C2"), FontFactory.GetFont("Arial", 10))));
                grandTotal += item.Total;
            }

            document.Add(itemsTable);
            document.Add(new Paragraph("\n"));
        }

        private void AddTotals(iTextSharp.text.Document document)
        {
            PdfPTable totalsTable = new PdfPTable(2);
            totalsTable.WidthPercentage = 50;
            totalsTable.HorizontalAlignment = Element.ALIGN_RIGHT;
            totalsTable.SetWidths(new float[] { 2, 1 });

            decimal subtotal = invoiceItems.Sum(item => item.Total);
            decimal tax = subtotal * 0.1m; // 10% tax for example
            decimal grandTotal = subtotal + tax;

            AddTotalRow(totalsTable, "Subtotal:", subtotal);
            AddTotalRow(totalsTable, "Tax (10%):", tax);

            PdfPCell grandTotalLabel = new PdfPCell(new Phrase("GRAND TOTAL:", FontFactory.GetFont("Arial", 12, iTextSharp.text.Font.BOLD)));
            grandTotalLabel.Border = PdfRectangle.NO_BORDER;
            grandTotalLabel.Padding = 8;
            totalsTable.AddCell(grandTotalLabel);

            PdfPCell grandTotalValue = new PdfPCell(new Phrase(grandTotal.ToString("C2"), FontFactory.GetFont("Arial", 12, iTextSharp.text.Font.BOLD)));
            grandTotalValue.BackgroundColor = new BaseColor(41, 128, 185);
            grandTotalValue.HorizontalAlignment = Element.ALIGN_RIGHT;
            grandTotalValue.Padding = 8;
            totalsTable.AddCell(grandTotalValue);

            document.Add(totalsTable);
        }

        private void AddTotalRow(PdfPTable table, string label, decimal value)
        {
            PdfPCell labelCell = new PdfPCell(new Phrase(label, FontFactory.GetFont("Arial", 10)));
            labelCell.Border = PdfRectangle.NO_BORDER;
            labelCell.Padding = 5;
            table.AddCell(labelCell);

            PdfPCell valueCell = new PdfPCell(new Phrase(value.ToString("C2"), FontFactory.GetFont("Arial", 10)));
            valueCell.Border = PdfRectangle.NO_BORDER;
            valueCell.HorizontalAlignment = Element.ALIGN_RIGHT;
            valueCell.Padding = 5;
            table.AddCell(valueCell);
        }

        private void AddTermsAndConditions(iTextSharp.text.Document document)
        {
            document.Add(new Paragraph("\n\n"));
            PdfPTable termsTable = new PdfPTable(1);
            termsTable.WidthPercentage = 100;
            termsTable.DefaultCell.Border = PdfRectangle.NO_BORDER;
            termsTable.DefaultCell.Padding = 5;

            PdfPCell termsHeader = new PdfPCell(new Phrase("Terms and Conditions:", FontFactory.GetFont("Arial", 10, iTextSharp.text.Font.BOLD)));
            termsHeader.Border = PdfRectangle.NO_BORDER;
            termsHeader.Padding = 5;
            termsTable.AddCell(termsHeader);

            string termsText = "1. Payment is due within the specified terms.\n" +
                              "2. Late payments are subject to a 1.5% monthly interest charge.\n" +
                              "3. All prices are in USD.\n" +
                              "4. Goods once sold cannot be returned or exchanged.\n" +
                              "5. This is a computer generated invoice and does not require a signature.";

            PdfPCell termsContent = new PdfPCell(new Phrase(termsText, FontFactory.GetFont("Arial", 9)));
            termsContent.Border = PdfRectangle.NO_BORDER;
            termsContent.Padding = 5;
            termsTable.AddCell(termsContent);

            document.Add(termsTable);
        }

        private void AddFooter(iTextSharp.text.Document document)
        {
            document.Add(new Paragraph("\n\n\n"));
            PdfPTable footerTable = new PdfPTable(1);
            footerTable.WidthPercentage = 100;
            footerTable.DefaultCell.Border = PdfRectangle.NO_BORDER;
            footerTable.DefaultCell.HorizontalAlignment = Element.ALIGN_CENTER;

            string footerText = "Thank you for your business!\n" +
                               "For any queries, please contact: accounts@globalbusiness.com | (555) 123-4567\n" +
                               "www.globalbusiness.com";

            PdfPCell footerCell = new PdfPCell(new Phrase(footerText, FontFactory.GetFont("Arial", 9, iTextSharp.text.Font.ITALIC, BaseColor.DARK_GRAY)));
            footerCell.Border = PdfRectangle.NO_BORDER;
            footerCell.HorizontalAlignment = Element.ALIGN_CENTER;
            footerTable.AddCell(footerCell);

            document.Add(footerTable);
        }
    }
}