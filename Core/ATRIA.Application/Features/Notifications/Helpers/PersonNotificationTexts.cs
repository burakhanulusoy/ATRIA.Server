using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Notifications.Helpers;

// Kişiye ve departman yöneticisine giden bildirimlerin metinleri (onaylı NotificationList tasarımı).
// İzinle ilgili olanlar LeaveNotificationTexts'te.
public static class PersonNotificationTexts
{
    // ---------- İŞ BİLGİLERİ ----------
    public static NotificationContent DepartmentChanged(string departmentName)
    {
        return new("Departmanın değişti", $"Artık {departmentName} departmanındasın.");
    }

    public static NotificationContent TitleChanged(string title)
    {
        return new("Ünvanın değişti", $"Yeni ünvanın: {title}");
    }

    public static NotificationContent BecameDepartmentManager(string departmentName)
    {
        return new($"{departmentName} departmanının yöneticisi oldun", "Ekibinin izin talepleri artık sana gelecek.");
    }

    // ---------- HESAP GÜVENLİĞİ ----------
    // Değer (numara, adres) hiçbirinde yazılmaz

    public static NotificationContent PasswordChanged(AppUser user)
    {
        return new("Şifren değiştirildi", IfNotYou(user));
    }

    public static NotificationContent PhoneChanged(AppUser user)
    {
        return new("Telefon numaran değiştirildi", IfNotYou(user));
    }

    public static NotificationContent EmailChanged(AppUser user)
    {
        return new("E-posta adresin değiştirildi", IfNotYou(user, "eski adresine gelen bağlantıdan"));
    }

    // Müdürün ya da İK'nın değiştirdiği telefon ve e-posta
    public static NotificationContent PhoneChangedBy(string actorName)
    {
        return new("Telefon numaran değiştirildi", $"{actorName} değiştirdi. Haberin yoksa İnsan Kaynakları'na yaz.");
    }

    // isManager: müdürün adresini İK değiştirir, bu yüzden müdür İK'ya yönlendirilmez
    public static NotificationContent EmailChangedBy(string actorName, bool isManager)
    {
        return new("E-posta adresin değiştirildi", isManager
            ? $"{actorName} değiştirdi. Haberin yoksa eski adresine gelen bağlantıdan hesabını güvenliğe al."
            : $"{actorName} değiştirdi. Haberin yoksa İnsan Kaynakları'na yaz.");
    }

    public static NotificationContent PhoneChangeScheduled(string actorName)
    {
        return new("Telefon numaran değiştirilecek",
            $"{actorName} yeni bir numara yazdı, 24 saat sonra geçerli olacak. İstemiyorsan Profilim'den iptal et.");
    }

    public static NotificationContent ScheduledPhoneApplied()
    {
        return new("Telefon numaran değiştirildi", "24 saat doldu, yeni numaran artık geçerli.");
    }

    // ---------- TOPLANTI ----------
    public static NotificationContent MissedInvitation(string meetingTitle, string invitedByName)
    {
        return new("Toplantı davetini kaçırdın", $"{meetingTitle}. {invitedByName} çağırdı.");
    }

    // ---------- DEPARTMAN YÖNETİCİSİNE ----------
    public static NotificationContent TeamMemberJoined(AppUser user)
    {
        return new($"{user.FullName} ekibine katıldı", user.Title);
    }

    public static NotificationContent TeamMemberMoved(AppUser user, string newDepartmentName)
    {
        return new($"{user.FullName} ekibinden ayrıldı", $"Artık {newDepartmentName} departmanında.");
    }

    public static NotificationContent TeamMemberClosed(AppUser user)
    {
        return new($"{user.FullName} ekibinden ayrıldı", "Hesabı kapatıldı.");
    }

    // Uygulama sahibinin e-postasında "Bu işlemi ben yapmadım" bağlantısı yoktur
    private static string IfNotYou(AppUser user, string link = "e-postandaki bağlantıdan")
    {
        return user.CompanyId is null
            ? "Sen yapmadıysan şifreni hemen yenile."
            : $"Sen yapmadıysan {link} hesabını güvenliğe al.";
    }
}