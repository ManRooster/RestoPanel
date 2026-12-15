using System.Text;
using RestoPanel.Core;
using RestoPanel.Interfaces;
using RestoPanel.Models;
using RestoPanel.UI;

namespace RestoPanel;

public partial class Form1
{
    private void ShowPaymentDialog()
    {
        Bill bill = SelectedBill ?? throw new BusinessException("Ödeme için açık adisyonu olan bir masa seçin.");
        decimal remaining = bill.CalculateRemainingAmount();
        using EditorDialog dialog = new("Tahsilat kaydet", $"Adisyon #{bill.Id} · Masa {TableNumber(selectedTable):00} · Kalan: {Currency(remaining)}\nKart tutarını POS cihazı onayladıktan sonra kaydedin.");
        ComboBox method = dialog.ChoiceField("Ödeme yöntemi", new[] { new Choice<int>(0, "Banka kartı"), new Choice<int>(1, "Nakit"), new Choice<int>(2, "Nakit + kart") });
        NumericUpDown cash = dialog.NumberField("Nakit tutarı (TRY)", 0, remaining, 2);
        NumericUpDown card = dialog.NumberField("Kart tutarı (TRY)", remaining, remaining, 2);
        NumericUpDown received = dialog.NumberField("Alınan nakit (TRY)", 0, 100_000_000, 2);
        string requestId = Guid.NewGuid().ToString();
        void SetMethod()
        {
            int choice = EditorDialog.Value<int>(method);
            cash.Enabled = choice != 0; card.Enabled = choice != 1; received.Enabled = choice != 0;
            cash.Value = choice == 0 ? 0 : choice == 1 ? remaining : decimal.Round(remaining / 2m, 2);
            card.Value = choice == 1 ? 0 : remaining - cash.Value;
            received.Value = cash.Value;
        }
        method.SelectedIndexChanged += (_, _) => SetMethod();
        cash.ValueChanged += (_, _) => { if (received.Value < cash.Value) received.Value = cash.Value; };
        SetMethod();
        PaymentReceipt? receipt = null;
        dialog.SaveRequested = () => receipt = service.RegisterPayment(bill.Id, cash.Value, card.Value, received.Value, requestId);
        if (dialog.ShowDialog(this) != DialogResult.OK || receipt is null) return;
        StringBuilder summary = new();
        // Interface dispatch: CashPayment adds change; CardPayment inherits the base virtual receipt.
        foreach (IPayment payment in receipt.Payments) summary.AppendLine(payment.GetReceiptSummary()).AppendLine();
        summary.AppendLine("Kalan tutar: " + Currency(receipt.Remaining));
        summary.AppendLine(receipt.Remaining == 0 ? "Adisyon kapatıldı. Masa yeniden kullanıma hazır." : "Kısmi tahsilat kaydedildi; adisyon açık.");
        ShowInfo("Tahsilat kaydedildi", summary.ToString());
    }
}
