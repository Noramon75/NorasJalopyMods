using System;

namespace NorasJalopyMods.Core
{
    // Changes of known, editable values, checked against the schema: the key must be editable, the
    // value of the field's type and inside its range. A value that is not saved yet is created with
    // the type the game reads. Throws ArgumentException with a reason the app can show.
    public static class SaveEdit
    {
        // An OffWhenMissing value is switched off by deleting its key, as the game's new game does.
        public static void Set(SaveGame save, string key, bool value)
        {
            SaveField field = Field(key, SaveKind.Bool);
            if (field.OffWhenMissing && !value)
            {
                Es2Record old = save.Get(key);
                if (old != null && !field.Matches(old)) { throw new ArgumentException(field.Label + " is stored as another type than the game reads; it is left as it is."); }
                save.Delete(key);
                return;
            }
            Put(save, field, r => r.With(value), t => Es2Record.Create(t, value));
        }

        public static void Set(SaveGame save, string key, int value)
        {
            SaveField field = Field(key, SaveKind.Int);
            Range(field, value);
            if (key == CityPort.RouteLevel)
            {
                // As Port to city: the town left goes with its layouts and motel room, and the
                // uncle stays there.
                string blocked = Blocked(save, key);
                if (blocked != null) { throw new ArgumentException(blocked); }
                int left = CityPort.RouteLevelWritable(save) ? save.Get(CityPort.RouteLevel).AsInt() : 0;
                Put(save, field, r => r.With(value), t => Es2Record.Create(t, value));
                CityPort.KeepUncle(save, left);
                if (save.FileExists(CityPort.TownLayout)) { save.DeleteFile(CityPort.TownLayout); }
                return;
            }
            int oldMoney = key == SaveSchema.MoneyKey ? (save.Get(key)?.AsInt() ?? 100) : 0;
            Put(save, field, r => r.With(value), t => Es2Record.Create(t, value));
            if (key == SaveSchema.MoneyKey) { KeepCents(save, oldMoney, value); }
        }

        public static void Set(SaveGame save, string key, float value)
        {
            SaveField field = Field(key, SaveKind.Float);
            Range(field, value);
            Put(save, field, r => r.With(value), t => Es2Record.Create(t, value));
        }

        public static void Set(SaveGame save, string key, Es2Color value)
        {
            foreach (float c in new[] { value.R, value.G, value.B, value.A })
            {
                if (float.IsNaN(c) || c < 0 || c > 1) { throw new ArgumentException("Colour parts go from 0 to 1."); }
            }
            Put(save, Field(key, SaveKind.Color), r => r.With(value), t => Es2Record.Create(t, value));
        }

        // Why an editable value cannot change in this save, or null: the route position needs the
        // tutorial done (before it the game does not save the car, as for Port to city).
        public static string Blocked(SaveGame save, string key)
        {
            if (key != CityPort.RouteLevel) { return null; }
            Es2Record tutorial = save.Get(CityPort.TutorialEntry);
            bool done = tutorial != null && tutorial.IsSingle && tutorial.Type == Es2ValueType.Boolean && tutorial.AsBool();
            return done ? null : "The route position can change only after the tutorial: before it the game does not save the car.";
        }

        // The cents of Money with cents as the mod reads them (0 when its key does not belong to the
        // money in the save).
        public static int Cents(SaveGame save)
        {
            Es2Record cents = save.Get(SaveSchema.CentsKey), money = save.Get(SaveSchema.MoneyKey);
            if (cents == null || !cents.IsSingle || cents.Type != Es2ValueType.Int32) { return 0; }
            int whole = money != null && money.IsSingle && money.Type == Es2ValueType.Int32 ? money.AsInt() : 100;
            return EcoMoneyCentsRules.Decode(cents.AsInt(), whole);
        }

        // Sets the cents (0 to 99) for the money in the save.
        public static void SetCents(SaveGame save, int cents)
        {
            if (cents < 0 || cents > 99) { throw new ArgumentException("Cents go from 0 to 99."); }
            Es2Record money = save.Get(SaveSchema.MoneyKey);
            int whole = money != null && money.IsSingle && money.Type == Es2ValueType.Int32 ? money.AsInt() : 100;
            Set(save, SaveSchema.CentsKey, EcoMoneyCentsRules.Encode(whole, cents));
        }

        // A changed amount of money takes its cents along, so Money with cents still finds them.
        static void KeepCents(SaveGame save, int oldMoney, int newMoney)
        {
            Es2Record cents = save.Get(SaveSchema.CentsKey);
            if (cents == null || !cents.IsSingle || cents.Type != Es2ValueType.Int32) { return; }
            int c = EcoMoneyCentsRules.Decode(cents.AsInt(), oldMoney);
            save.Set(SaveSchema.CentsKey, cents.With(EcoMoneyCentsRules.Encode(newMoney, c)));
        }

        static SaveField Field(string key, SaveKind kind)
        {
            SaveField field = SaveSchema.Find(key);
            if (field == null || !field.Editable) { throw new ArgumentException("\"" + key + "\" cannot be edited."); }
            if (field.Kind != kind) { throw new ArgumentException(field.Label + " is a " + field.Kind + " value, not " + kind + "."); }
            return field;
        }

        static void Range(SaveField field, double value)
        {
            string problem = field.CheckRange(value);
            if (problem != null) { throw new ArgumentException(problem); }
        }

        static void Put(SaveGame save, SaveField field, Func<Es2Record, Es2Record> change, Func<string, Es2Record> create)
        {
            Es2Record old = save.Get(field.Key);
            if (old != null && !field.Matches(old)) { throw new ArgumentException(field.Label + " is stored as another type than the game reads; it is left as it is."); }
            SaveGame.SplitKey(field.Key, out string file, out string tag);
            save.Set(field.Key, old != null ? change(old) : create(tag));
        }
    }
}
