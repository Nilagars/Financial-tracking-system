using System;
using FinanceTracker.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace FinanceTracker.Api.Data.Migrations
{
    [DbContext(typeof(AppDbContext))]
    partial class AppDbContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder.HasAnnotation("ProductVersion", "8.0.11");

            modelBuilder.Entity("FinanceTracker.Api.Domain.Account", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("INTEGER");

                b.Property<decimal>("Balance")
                    .HasPrecision(18, 2)
                    .HasColumnType("TEXT");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("TEXT");

                b.Property<int>("UserId")
                    .HasColumnType("INTEGER");

                b.HasKey("Id");

                b.HasIndex("UserId", "Name")
                    .IsUnique();

                b.ToTable("Accounts");
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.Category", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("INTEGER");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("TEXT");

                b.Property<int>("Type")
                    .HasColumnType("INTEGER");

                b.HasKey("Id");

                b.HasIndex("Name", "Type")
                    .IsUnique();

                b.ToTable("Categories");

                b.HasData(
                    new { Id = 1, Name = "Зарплата", Type = 1 },
                    new { Id = 2, Name = "Подработка", Type = 1 },
                    new { Id = 3, Name = "Подарки", Type = 1 },
                    new { Id = 4, Name = "Продукты", Type = 2 },
                    new { Id = 5, Name = "Транспорт", Type = 2 },
                    new { Id = 6, Name = "Развлечения", Type = 2 },
                    new { Id = 7, Name = "Жильё", Type = 2 },
                    new { Id = 8, Name = "Здоровье", Type = 2 },
                    new { Id = 9, Name = "Прочее", Type = 2 });
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.FinancialOperation", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("INTEGER");

                b.Property<int>("AccountId")
                    .HasColumnType("INTEGER");

                b.Property<decimal>("Amount")
                    .HasPrecision(18, 2)
                    .HasColumnType("TEXT");

                b.Property<int?>("CategoryId")
                    .HasColumnType("INTEGER");

                b.Property<string>("Comment")
                    .HasMaxLength(500)
                    .HasColumnType("TEXT");

                b.Property<DateTime>("Date")
                    .HasColumnType("TEXT");

                b.Property<int>("Kind")
                    .HasColumnType("INTEGER");

                b.Property<Guid?>("TransferId")
                    .HasColumnType("TEXT");

                b.HasKey("Id");

                b.HasIndex("CategoryId");

                b.HasIndex("TransferId");

                b.HasIndex("AccountId", "Date");

                b.ToTable("FinancialOperations");
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.User", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("INTEGER");

                b.Property<string>("FirstName")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("TEXT");

                b.Property<string>("LastName")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("TEXT");

                b.HasKey("Id");

                b.ToTable("Users");
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.Account", b =>
            {
                b.HasOne("FinanceTracker.Api.Domain.User", "User")
                    .WithMany("Accounts")
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Restrict)
                    .IsRequired();

                b.Navigation("User");
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.FinancialOperation", b =>
            {
                b.HasOne("FinanceTracker.Api.Domain.Account", "Account")
                    .WithMany("Operations")
                    .HasForeignKey("AccountId")
                    .OnDelete(DeleteBehavior.Restrict)
                    .IsRequired();

                b.HasOne("FinanceTracker.Api.Domain.Category", "Category")
                    .WithMany("Operations")
                    .HasForeignKey("CategoryId")
                    .OnDelete(DeleteBehavior.Restrict);

                b.Navigation("Account");

                b.Navigation("Category");
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.Account", b =>
            {
                b.Navigation("Operations");
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.Category", b =>
            {
                b.Navigation("Operations");
            });

            modelBuilder.Entity("FinanceTracker.Api.Domain.User", b =>
            {
                b.Navigation("Accounts");
            });
#pragma warning restore 612, 618
        }
    }
}
