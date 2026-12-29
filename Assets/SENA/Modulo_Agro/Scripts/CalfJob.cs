using System;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    public enum CalfStage { Choose, Approach, Hazard, Temperature, Record, Feed, Store, Done }

    /// <summary>Los tres terneros del corral: el débil echado es el que necesita atención.</summary>
    public enum CalfPick { Weak, Active, Third }

    public enum ApproachSide { Front, Side, Behind }

    public enum CalfMistake { None, WrongCalf, FromBehind, FromFront, ClearFloor, NoGloves, WrongRecord, NotEmptied, NoTare, Short, Waste, Dirty }

    /// <summary>
    /// La báscula con el balde: sin la tara pesa también el balde. Lo que se vierte solo cuenta con el balde sobre el plato.
    /// </summary>
    public sealed class FeedScale
    {
        private readonly double _bucket;
        private double _tare;

        public FeedScale(double bucketKilograms) => _bucket = Math.Max(0.0, bucketKilograms);

        public bool OnPlate { get; private set; }
        public bool Tared { get; private set; }
        /// <summary>Kilos de concentrado en el balde.</summary>
        public double Contents { get; private set; }
        /// <summary>Lo que marca la pantalla: el balde y su contenido menos la tara, o cero sin nada en el plato.</summary>
        public double Reading => OnPlate ? _bucket + Contents - _tare : 0.0;

        public void Place(bool onPlate) => OnPlate = onPlate;

        /// <summary>Pone la pantalla en cero con lo que hay en el plato. Falso si el plato está vacío.</summary>
        public bool Tare()
        {
            if (!OnPlate) return false;
            _tare = _bucket + Contents;
            Tared = true;
            return true;
        }

        /// <summary>Lo vertido cae en el balde solo si está sobre la báscula.</summary>
        internal bool Add(double kilograms)
        {
            if (!OnPlate || kilograms <= 0.0) return false;
            Contents += kilograms;
            return true;
        }

        internal void Set(double kilograms) => Contents = Math.Max(0.0, kilograms);

        /// <summary>El balde se vacía: lo servido vuelve al bulto o pasa al comedero.</summary>
        public void Empty() => Contents = 0.0;
    }

    /// <summary>
    /// Los terneros sin Unity (tarea 3): se elige al débil, se llega por el costado, se atiende el peligro del corral, la
    /// temperatura se toma con guantes y quieta, se registra, se vacía el comedero antes de servir la ración pesada con la tara
    /// y el termómetro se guarda limpio. Lo rechazado queda pendiente: si el error queda definitivo, <see cref="Overrule"/> lo
    /// da por hecho y la tarea sigue. Los guantes y el comedero sin vaciar no se pasan por alto: sus eventos bloquean.
    /// </summary>
    public sealed class CalfJob
    {
        private readonly CalfSettings _settings;
        private bool _glovesMissed;
        private CalfMistake _pending;
        private bool _pendingFromPour;

        public CalfJob(CalfSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Scale = new FeedScale(settings.bucketKilograms);
        }

        public CalfStage Stage { get; private set; } = CalfStage.Choose;
        public FeedScale Scale { get; }
        public bool GlovesWorn { get; private set; }
        public bool IsThermometerDirty { get; private set; }
        public bool IsFeederEmpty { get; private set; }

        // ---------- Ternero, acercamiento y peligro ----------

        public CalfMistake Choose(CalfPick pick)
        {
            if (Stage != CalfStage.Choose) return CalfMistake.None;
            if (pick != CalfPick.Weak) return Refuse(CalfMistake.WrongCalf);
            Advance(CalfStage.Approach);
            return CalfMistake.None;
        }

        public CalfMistake Approach(ApproachSide side)
        {
            if (Stage != CalfStage.Approach) return CalfMistake.None;
            switch (side)
            {
                case ApproachSide.Behind: return Refuse(CalfMistake.FromBehind);
                case ApproachSide.Front: return Refuse(CalfMistake.FromFront);
                default:
                    Advance(CalfStage.Hazard);
                    return CalfMistake.None;
            }
        }

        /// <param name="hazard">Verdadero si señaló el sitio donde está el peligro.</param>
        public CalfMistake Inspect(bool hazard)
        {
            if (Stage != CalfStage.Hazard) return CalfMistake.None;
            if (!hazard) return Refuse(CalfMistake.ClearFloor);
            Advance(CalfStage.Temperature);
            return CalfMistake.None;
        }

        // ---------- Guantes y temperatura ----------

        /// <summary>Se puso los guantes. Verdadero si corrige haber tomado el termómetro sin ellos.</summary>
        public bool WearGloves()
        {
            if (GlovesWorn) return false;
            GlovesWorn = true;
            bool corrects = _glovesMissed;
            _glovesMissed = false;
            return corrects;
        }

        /// <summary>Tomó el termómetro para medir. Sin guantes se rechaza siempre: no hay error definitivo que lo pase por alto.</summary>
        public CalfMistake TouchThermometer()
        {
            if (Stage != CalfStage.Temperature || GlovesWorn) return CalfMistake.None;
            _glovesMissed = true;
            return CalfMistake.NoGloves;
        }

        /// <summary>La lectura quedó fija. Sin guantes no cuenta; con ellos, el termómetro usado queda sucio.</summary>
        public void Measured()
        {
            if (Stage != CalfStage.Temperature || !GlovesWorn) return;
            IsThermometerDirty = true;
            Advance(CalfStage.Record);
        }

        public CalfMistake Record(bool correct)
        {
            if (Stage != CalfStage.Record) return CalfMistake.None;
            if (!correct) return Refuse(CalfMistake.WrongRecord);
            Advance(CalfStage.Feed);
            return CalfMistake.None;
        }

        // ---------- Comedero y ración ----------

        /// <summary>Se retiró el alimento viejo del comedero.</summary>
        public void Empty()
        {
            if (Stage == CalfStage.Feed) IsFeederEmpty = true;
        }

        /// <summary>Concentrado que cae en el balde. Avisa el desperdicio una vez, cuando lo servido pasa de la ración.</summary>
        public CalfMistake PourIntoBucket(double kilograms)
        {
            double before = Scale.Contents;
            if (!Scale.Add(kilograms)) return CalfMistake.None;
            double limit = _settings.ration + _settings.tolerance;
            if (before > limit || Scale.Contents <= limit) return CalfMistake.None;
            _pending = CalfMistake.Waste;
            _pendingFromPour = true;
            return CalfMistake.Waste;
        }

        /// <summary>El balde se vació en el comedero. Sobre los restos se rechaza y lo servido sigue en el balde.</summary>
        public CalfMistake Serve()
        {
            if (Stage != CalfStage.Feed) return CalfMistake.None;
            if (!IsFeederEmpty)
            {
                _pending = CalfMistake.None;
                return CalfMistake.NotEmptied;
            }
            if (!Scale.Tared) return Refuse(CalfMistake.NoTare);
            if (Scale.Contents < _settings.ration - _settings.tolerance) return Refuse(CalfMistake.Short);
            if (Scale.Contents > _settings.ration + _settings.tolerance) return Refuse(CalfMistake.Waste);
            Served();
            return CalfMistake.None;
        }

        // ---------- Termómetro al kit ----------

        public void CleanThermometer() => IsThermometerDirty = false;

        public CalfMistake Store()
        {
            if (Stage != CalfStage.Store) return CalfMistake.None;
            if (IsThermometerDirty) return Refuse(CalfMistake.Dirty);
            Advance(CalfStage.Done);
            return CalfMistake.None;
        }

        // ---------- Error definitivo ----------

        /// <summary>El último rechazo quedó definitivo: se da por hecho lo que pedía y se sigue.</summary>
        public void Overrule()
        {
            CalfMistake pending = _pending;
            bool fromPour = _pendingFromPour;
            _pending = CalfMistake.None;
            _pendingFromPour = false;
            switch (pending)
            {
                case CalfMistake.WrongCalf when Stage == CalfStage.Choose:
                    Advance(CalfStage.Approach);
                    break;
                case CalfMistake.FromBehind when Stage == CalfStage.Approach:
                case CalfMistake.FromFront when Stage == CalfStage.Approach:
                    Advance(CalfStage.Hazard);
                    break;
                case CalfMistake.ClearFloor when Stage == CalfStage.Hazard:
                    Advance(CalfStage.Temperature);
                    break;
                case CalfMistake.WrongRecord when Stage == CalfStage.Record:
                    Advance(CalfStage.Feed);
                    break;
                case CalfMistake.Waste when fromPour:
                    Scale.Set(_settings.ration);
                    break;
                case CalfMistake.NoTare when Stage == CalfStage.Feed:
                case CalfMistake.Short when Stage == CalfStage.Feed:
                case CalfMistake.Waste when Stage == CalfStage.Feed:
                    Served();
                    break;
                case CalfMistake.Dirty when Stage == CalfStage.Store:
                    Advance(CalfStage.Done);
                    break;
            }
        }

        private void Served()
        {
            Scale.Empty();
            Advance(CalfStage.Store);
        }

        private void Advance(CalfStage stage)
        {
            _pending = CalfMistake.None;
            _pendingFromPour = false;
            Stage = stage;
        }

        private CalfMistake Refuse(CalfMistake mistake)
        {
            _pending = mistake;
            _pendingFromPour = false;
            return mistake;
        }
    }

    /// <summary>D6: el lado del acercamiento se mide en el plano del piso, desde hacia dónde mira la cabeza del animal.</summary>
    public static class CalfApproach
    {
        /// <param name="head">Hacia dónde mira la cabeza.</param>
        /// <param name="toVisor">Del animal al visor.</param>
        public static ApproachSide Classify(Vector3 head, Vector3 toVisor, float sideFrom, float sideTo)
        {
            float angle = Vector3.Angle(new Vector3(head.x, 0f, head.z), new Vector3(toVisor.x, 0f, toVisor.z));
            if (angle < sideFrom) return ApproachSide.Front;
            return angle > sideTo ? ApproachSide.Behind : ApproachSide.Side;
        }
    }

    /// <summary>El termómetro en la base de la cola: lejos de la silueta no mide; movido, la lectura empieza de nuevo.</summary>
    public static class ThermometerContact
    {
        public static ProbeContact Classify(float distance, float radius, float speed, float steadySpeed)
        {
            if (distance > radius) return ProbeContact.Outside;
            return speed > steadySpeed ? ProbeContact.Touching : ProbeContact.Clear;
        }
    }
}
