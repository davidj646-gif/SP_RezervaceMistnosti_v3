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
        public static bool UlozitData(DbContext context, IDialogy dialogy)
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

        public static bool PovolitZavreni(DbContext context, IDialogy dialogy, bool maZmeny, Func<bool> ulozit)
        {
            if (!maZmeny)
                return true;

            switch (dialogy.NeulozeneZmeny())
            {
                case VolbaZmen.Ulozit:
                    return ulozit();
                case VolbaZmen.Zahodit:
                    context.ChangeTracker.Clear();
                    return true;
                default:
                    return false;
            }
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
