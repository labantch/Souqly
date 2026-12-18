using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Configurations.Identity;

internal sealed class GovernorateConfiguration : IEntityTypeConfiguration<Governorate>
{
    public void Configure(EntityTypeBuilder<Governorate> builder)
    {
        builder.ToTable("Governorates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
        builder.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        builder.HasData(
            new Governorate { Id = 1, Name = "Cairo", NameAr = "القاهرة" },
            new Governorate { Id = 2, Name = "Giza", NameAr = "الجيزة" },
            new Governorate { Id = 3, Name = "Qalyubia", NameAr = "القليوبية" },
            new Governorate { Id = 4, Name = "Alexandria", NameAr = "الإسكندرية" },
            new Governorate { Id = 5, Name = "Beheira", NameAr = "البحيرة" },
            new Governorate { Id = 6, Name = "Matrouh", NameAr = "مطروح" },
            new Governorate { Id = 7, Name = "Kafr El Sheikh", NameAr = "كفر الشيخ" },
            new Governorate { Id = 8, Name = "Dakahlia", NameAr = "الدقهلية" },
            new Governorate { Id = 9, Name = "Damietta", NameAr = "دمياط" },
            new Governorate { Id = 10, Name = "Sharqia", NameAr = "الشرقية" },
            new Governorate { Id = 11, Name = "Gharbia", NameAr = "الغربية" },
            new Governorate { Id = 12, Name = "Monufia", NameAr = "المنوفية" },
            new Governorate { Id = 13, Name = "Ismailia", NameAr = "الإسماعيلية" },
            new Governorate { Id = 14, Name = "Port Said", NameAr = "بورسعيد" },
            new Governorate { Id = 15, Name = "Suez", NameAr = "السويس" },
            new Governorate { Id = 16, Name = "North Sinai", NameAr = "شمال سيناء" },
            new Governorate { Id = 17, Name = "South Sinai", NameAr = "جنوب سيناء" },
            new Governorate { Id = 18, Name = "Beni Suef", NameAr = "بني سويف" },
            new Governorate { Id = 19, Name = "Faiyum", NameAr = "الفيوم" },
            new Governorate { Id = 20, Name = "Minya", NameAr = "المنيا" },
            new Governorate { Id = 21, Name = "Asyut", NameAr = "أسيوط" },
            new Governorate { Id = 22, Name = "Sohag", NameAr = "سوهاج" },
            new Governorate { Id = 23, Name = "Qena", NameAr = "قنا" },
            new Governorate { Id = 24, Name = "Luxor", NameAr = "الأقصر" },
            new Governorate { Id = 25, Name = "Aswan", NameAr = "أسوان" },
            new Governorate { Id = 26, Name = "Red Sea", NameAr = "البحر الأحمر" },
            new Governorate { Id = 27, Name = "New Valley", NameAr = "الوادي الجديد" });
    }
}
