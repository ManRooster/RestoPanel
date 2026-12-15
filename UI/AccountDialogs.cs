using RestoPanel.Core;

namespace RestoPanel.UI;

internal static class AccountDialogs
{
    public static bool ChangePassword(IWin32Window owner, RestaurantService service)
    {
        using EditorDialog dialog = new("Şifre değiştir", "Yeni şifreniz 10–128 karakter olmalı. Geçici şifreyle giriş yaptıysanız devam etmek için şifrenizi değiştirin.");
        TextBox old = dialog.TextField("Mevcut şifre", password: true);
        TextBox password = dialog.TextField("Yeni şifre", password: true);
        TextBox confirm = dialog.TextField("Yeni şifre tekrar", password: true);
        dialog.SaveRequested = () => { if (password.Text != confirm.Text) throw new BusinessException("Yeni şifreler eşleşmiyor."); service.ChangePassword(old.Text, password.Text); };
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }
}
