using DataEntity;
using DataEntity.Data;
using DataEntity.Data.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SP_RezervaceMistnosti.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Data.Common;

namespace Sklad
{
    internal static class Globals
    {
        public static RezervaceDbContext context { get; set; } = null!;

        public static bool UlozitData(IDialogy dialogy)
        {
            var chyby = context.ChangeTracker.Entries<BaseModel>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified)
                .SelectMany(Overit)
                .Select(chyba => chyba.ErrorMessage)
                .Distinct()
                .ToList();

            if (chyby.Count > 0)
            {
                dialogy.Varovani(string.Join(Environment.NewLine, chyby), "Zkontrolujte údaje");
                return false;
            }

            try
            {
                context.SaveChanges();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                dialogy.Varovani("Záznam mezitím někdo změnil nebo smazal. Zavřete formulář a načtěte údaje znovu.",
                    "Záznam se změnil");
            }
            catch (Exception chyba) when (chyba is DbUpdateException or DbException)
            {
                ZobrazitChybuDatabaze(dialogy, "Změny se nepodařilo uložit.", chyba);
            }

            return false;
        }

        public static bool PovolitZavreni(IDialogy dialogy, bool maZmeny, Func<bool> ulozit, Action predVracenim)
        {
            if (!maZmeny)
                return true;

            switch (dialogy.NeulozeneZmeny())
            {
                case VolbaZmen.Ulozit:
                    return ulozit();
                case VolbaZmen.Zahodit:
                    try
                    {
                        predVracenim();
                        Vratit();
                        return true;
                    }
                    catch (DbException chyba)
                    {
                        ZobrazitChybuDatabaze(dialogy, "Změny se nepodařilo vrátit.", chyba);
                        return false;
                    }
                default:
                    return false;
            }
        }

        public static void Vratit()
        {
            foreach (var zaznam in context.ChangeTracker.Entries().ToList())
            {
                if (zaznam.State == EntityState.Added)
                    zaznam.State = EntityState.Detached;
                else if (zaznam.State is EntityState.Modified or EntityState.Deleted)
                    zaznam.Reload();
            }
        }

        public static void UvolnitNactene<TEntity>() where TEntity : BaseModel
        {
            // Další otevření dialogu načte aktuální hodnoty do stejného kontextu.
            foreach (var zaznam in context.ChangeTracker.Entries<TEntity>()
                         .Where(z => z.State == EntityState.Unchanged).ToList())
                zaznam.State = EntityState.Detached;
        }

        public static void ZobrazitChybuDatabaze(IDialogy dialogy, string zprava, Exception chyba)
        {
            string text = zprava + Environment.NewLine + Environment.NewLine + chyba.GetBaseException().Message;
            dialogy.Chyba(text, "Chyba databáze");
        }

        private static IReadOnlyList<ValidationResult> Overit(EntityEntry<BaseModel> zaznam)
        {
            if (zaznam.Entity is not Rezervace || zaznam.State != EntityState.Modified)
                return zaznam.Entity.ValidateAll();

            // Úprava detailu starší rezervace smí zachovat původní termín načtený z databáze.
            return zaznam.Entity.ValidateAll(new Dictionary<object, object?>
            {
                [nameof(Rezervace.CasOd)] = zaznam.OriginalValues[nameof(Rezervace.CasOd)],
                [nameof(Rezervace.CasDo)] = zaznam.OriginalValues[nameof(Rezervace.CasDo)]
            });
        }
    }
}
