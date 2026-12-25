using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace ContasAPagar
{
    // =========================================================================
    // DATA MODELS
    // =========================================================================
    [DataContract]
    public class BillDefinition
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public string Category { get; set; }
        [DataMember] public decimal Amount { get; set; }
        [DataMember] public int DueDay { get; set; }
        [DataMember] public int StartMonth { get; set; } // 1..12
        [DataMember] public int StartYear { get; set; }  // e.g. 2026
        [DataMember] public int RecurrenceCount { get; set; } // 0 = Fixa/Contínua (todo mês), >0 = Quantidade de meses/parcelas
        [DataMember] public string Notes { get; set; }
        [DataMember] public bool Active { get; set; }
        [DataMember] public bool IsVariableAmount { get; set; } // true = valor muda todo mês (luz, água...)
        [DataMember] public string PersonId { get; set; } // pessoa para quem a conta é paga

        public BillDefinition()
        {
            Id = Guid.NewGuid().ToString("N");
            Category = "Casa";
            DueDay = 10;
            StartMonth = DateTime.Now.Month;
            StartYear = DateTime.Now.Year;
            RecurrenceCount = 12;
            Notes = "";
            Active = true;
            IsVariableAmount = false;
            PersonId = Person.MainPersonId;
        }

        public int StartMonthIndex
        {
            get { return StartYear * 12 + (StartMonth - 1); }
        }

        public bool AppliesToMonth(int year, int month, out int installmentNumber)
        {
            installmentNumber = 0;
            if (!Active) return false;
            int targetIdx = year * 12 + (month - 1);
            int diff = targetIdx - StartMonthIndex;
            if (diff < 0) return false;
            if (RecurrenceCount > 0 && diff >= RecurrenceCount) return false;
            installmentNumber = diff + 1;
            return true;
        }

        public DateTime GetDueDateForMonth(int year, int month)
        {
            int maxDays = DateTime.DaysInMonth(year, month);
            int day = Math.Min(Math.Max(1, DueDay), maxDays);
            return new DateTime(year, month, day);
        }
    }

    [DataContract]
    public class MonthlyPaymentRecord
    {
        [DataMember] public string BillId { get; set; }
        [DataMember] public int Year { get; set; }
        [DataMember] public int Month { get; set; }
        [DataMember] public bool IsPaid { get; set; }
        [DataMember] public string PaidDateStr { get; set; } // "dd/MM/yyyy"
        [DataMember] public decimal CustomAmount { get; set; } // 0 = use BillDefinition.Amount
        [DataMember] public string CustomNotes { get; set; }
    }

    [DataContract]
    public class Person
    {
        public const string MainPersonId = "principal";
        public const string MainPersonDefaultName = "Minha Casa";

        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }

        public Person()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "";
        }

        public bool IsMain
        {
            get { return Id == MainPersonId; }
        }
    }

    [DataContract]
    public class AppDatabase
    {
        [DataMember] public List<BillDefinition> Bills { get; set; }
        [DataMember] public List<MonthlyPaymentRecord> Payments { get; set; }
        [DataMember] public List<Person> People { get; set; }

        public AppDatabase()
        {
            Bills = new List<BillDefinition>();
            Payments = new List<MonthlyPaymentRecord>();
            People = new List<Person>();
            EnsureIntegrity();
        }

        /// <summary>
        /// Garante dados consistentes (inclusive para bancos salvos por versões antigas,
        /// que não tinham pessoas): sempre existe a pessoa principal e toda conta tem dono.
        /// </summary>
        public void EnsureIntegrity()
        {
            if (Bills == null) Bills = new List<BillDefinition>();
            if (Payments == null) Payments = new List<MonthlyPaymentRecord>();
            if (People == null) People = new List<Person>();

            People.RemoveAll(p => p == null || string.IsNullOrEmpty(p.Id));
            if (!People.Any(p => p.IsMain))
            {
                People.Insert(0, new Person { Id = Person.MainPersonId, Name = Person.MainPersonDefaultName });
            }
            foreach (var p in People)
            {
                if (string.IsNullOrWhiteSpace(p.Name))
                    p.Name = p.IsMain ? Person.MainPersonDefaultName : "Sem nome";
            }

            Payments.RemoveAll(p => p == null);
            Bills.RemoveAll(b => b == null);
            foreach (var b in Bills)
            {
                if (string.IsNullOrEmpty(b.Id)) b.Id = Guid.NewGuid().ToString("N");
                if (string.IsNullOrEmpty(b.PersonId) || !People.Any(p => p.Id == b.PersonId))
                    b.PersonId = Person.MainPersonId;
            }
        }

        public MonthlyPaymentRecord FindPayment(string billId, int year, int month)
        {
            foreach (var p in Payments)
            {
                if (p.Year == year && p.Month == month && p.BillId == billId) return p;
            }
            return null;
        }

        public MonthlyPaymentRecord GetOrCreatePayment(string billId, int year, int month)
        {
            var rec = FindPayment(billId, year, month);
            if (rec == null)
            {
                rec = new MonthlyPaymentRecord
                {
                    BillId = billId,
                    Year = year,
                    Month = month,
                    PaidDateStr = "",
                    CustomNotes = ""
                };
                Payments.Add(rec);
            }
            return rec;
        }

        public Person GetPerson(string personId)
        {
            return People.FirstOrDefault(p => p.Id == personId)
                ?? People.FirstOrDefault(p => p.IsMain);
        }

        public string GetPersonName(string personId)
        {
            var p = GetPerson(personId);
            return p != null ? p.Name : Person.MainPersonDefaultName;
        }

        /// <summary>Pessoa principal primeiro, depois as demais em ordem alfabética.</summary>
        public List<Person> OrderedPeople()
        {
            return People
                .OrderBy(p => p.IsMain ? 0 : 1)
                .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }
}
