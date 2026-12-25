using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

// Identity'nin kendi alanlarının (Email, UserName...) ayarlarını Identity zaten yapıyor; burada sadece bizim eklediklerimiz var.
public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("Users");   // "AspNetUsers" yerine

        builder.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Title).HasMaxLength(150).IsRequired();
        // Zorunlu değil: taslakta kullanıcı adı henüz yok
        builder.Property(u => u.LoginName).HasMaxLength(100);
        builder.Property(u => u.ProfilePhotoPath).HasMaxLength(500);
        builder.Property(u => u.Status).HasConversion<string>().HasMaxLength(30);

        builder.Property(u => u.PendingPhoneNumber).HasMaxLength(20);

        // FullName hesaplanan bir alan, sütunu yok. EF zaten eşlemezdi; okuyan kişi anlasın diye açıkça yazıyoruz.
        builder.Ignore(u => u.FullName);

        // Kullanıcı adı ŞİRKET İÇİNDE benzersiz: ABC'de bir "ahmet.yilmaz", Nova'da başka bir "ahmet.yilmaz" olabilir.
        builder.HasIndex(u => new { u.CompanyId, u.LoginName }).IsUnique();


        // Cep telefonu ŞİRKET İÇİNDE tek hesapta olabilir: doğrulama kodu yanlış kişiye gitmesin.
        // Telefonu olmayanlar ve kapatılmış hesaplar sayılmaz (ayrılan kişinin numarası yeni gelene verilebilir).
        // Handler'lar önceden kontrol edip açık bir mesaj döner; indeks aynı anda gelen iki kayda karşı son güvencedir.
        builder.HasIndex(u => new { u.CompanyId, u.PhoneNumber })
            .IsUnique()
            .HasFilter("\"PhoneNumber\" IS NOT NULL AND \"Status\" <> 'Closed'");


        // ŞİRKET İLİŞKİSİ. CompanyId nullable: uygulama sahibinin şirketi yok.
        // (Departman ilişkisini DepartmentConfiguration'da tanımladık; aynı ilişkiyi iki yerde yazmıyoruz.)
        builder.HasOne(u => u.Company)
               .WithMany(c => c.Users)
               .HasForeignKey(u => u.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);


        // Metin olarak saklanır ("Busy"). HasDefaultValue: migration mevcut kullanıcılara "Available" yazar.
        // (Olmasaydı mevcut satırlara boş metin yazılırdı ve okunurken enum'a çevrilemezdi.)
        builder.Property(u => u.ChosenStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(PresenceStatus.Available);

        // Profilim > Bildirimler (P9): migration mevcut kullanıcılara "açık" yazar.
        // HasSentinel(true): EF true'yu "değer verilmedi" sayar ve veritabanının varsayılanını (true) kullanır;
        // false verildiyse false yazılır. (Sentinel olmasaydı EF false'u "verilmedi" sayıp true yazardı.)
        builder.Property(u => u.MessageSoundEnabled).HasDefaultValue(true).HasSentinel(true);
        builder.Property(u => u.MeetingAlertsEnabled).HasDefaultValue(true).HasSentinel(true);
        builder.Property(u => u.MuteDuringMeetings).HasDefaultValue(true).HasSentinel(true);
        builder.Property(u => u.DesktopNotificationsEnabled).HasDefaultValue(true).HasSentinel(true);
        builder.Property(u => u.NotificationSoundEnabled).HasDefaultValue(true).HasSentinel(true);


        // Masa: bir grubun bir masasında en fazla bir kişi oturur.
        // Filtre: masası olmayanlar (NULL) kurala dahil değil.
        builder.HasOne(u => u.DeskGroup)
            .WithMany(g => g.Users)
            .HasForeignKey(u => u.DeskGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(u => new { u.DeskGroupId, u.DeskIndex })
            .IsUnique()
            .HasFilter("\"DeskGroupId\" IS NOT NULL");

    }
}