using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace DataEntity.Data.Base
{
    public abstract class BaseModel : IDataErrorInfo
    {

        #region "validace"

        string IDataErrorInfo.Error
        {
            get
            {
                //return null;
                throw new NotSupportedException("IDataErrorInfo.Error is not supported, use IDataErrorInfo.this[propertyName] instead.");
            }
        }

        string IDataErrorInfo.this[string propertyName]
        {
            get
            {
                // return null;
                return OnValidate(propertyName);
            }
        }



        protected virtual string OnValidate(string propertyName)
        {
            if (string.IsNullOrEmpty(propertyName))
                throw new ArgumentException("Invalid property name", propertyName);

            string error = string.Empty;
            var property = GetType().GetProperty(propertyName)
                ?? throw new ArgumentException("Invalid property name", nameof(propertyName));
            var value = property.GetValue(this);
            var results = new List<ValidationResult>(1);

            var context = new ValidationContext(this, null, null) { MemberName = propertyName };

            var result = Validator.TryValidateProperty(value, context, results);

            if (!result)
            {
                var validationResult = results.FirstOrDefault();
                error = validationResult?.ErrorMessage ?? string.Empty;
            }

            return error;
        }

        /// <summary>Vrátí všechny validační výsledky pro celý objekt (všechny vlastnosti).</summary>
        public IReadOnlyList<ValidationResult> ValidateAll(IDictionary<object, object?>? polozky = null)
        {
            var results = new List<ValidationResult>();
            var context = new ValidationContext(this, null, polozky);
            Validator.TryValidateObject(this, context, results, validateAllProperties: true);
            return results;
        }


        /// <summary>Počet chyb dle DataAnnotations.</summary>
        public int ErrorsCount => ValidateAll().Count;

        /// <summary>True, pokud objekt nemá žádné validační chyby.</summary>
        public bool IsValid => ErrorsCount == 0;



        #endregion

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public DateTime Datum { get; set; }

    }
}
