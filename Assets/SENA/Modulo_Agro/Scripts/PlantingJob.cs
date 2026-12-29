using System;

namespace Sena.Modulo.Agro
{
    /// <summary>En qué parte de la siembra va la persona.</summary>
    public enum PlantingStage
    {
        /// <summary>Elige dónde sembrar.</summary>
        Zone,
        /// <summary>Extiende la cinta desde el cafeto y clava la estaca.</summary>
        Tape,
        /// <summary>Gira el barreno hasta la marca de 15 cm.</summary>
        Drill,
        /// <summary>Quita la bolsa y pone la plántula en el hoyo.</summary>
        Seedling,
        Cover,
        Record,
        /// <summary>Limpia y guarda las herramientas.</summary>
        Store,
        Done
    }

    /// <summary>Las tres zonas del lote.</summary>
    public enum SoilPlot { Stony, Waterlogged, Loose }

    /// <summary>Lo que la siembra no acepta. Cada uno tiene su aviso y su evento.</summary>
    public enum PlantingMistake { None, Stony, Waterlogged, ShortTape, Shallow, Bagged, WrongRecord, Dirty }

    /// <summary>Cómo tomó la primera herramienta: con los guantes puestos o sin ellos.</summary>
    public enum GloveCheck
    {
        /// <summary>Ya se juzgó con una herramienta anterior.</summary>
        None,
        Worn,
        Missing
    }

    /// <summary>
    /// Siembra del cafeto sin Unity (tarea 2). Cada paso exige el anterior: zona apta, cinta extendida hasta la distancia
    /// de siembra antes de la estaca, hoyo a la profundidad antes de la plántula, la plántula sin bolsa, la planilla bien
    /// llenada y las herramientas limpias. Lo rechazado queda pendiente: si el error queda definitivo,
    /// <see cref="Overrule"/> lo da por hecho y la tarea sigue. La zona no apta no se pasa por alto: su evento bloquea.
    /// </summary>
    public sealed class PlantingJob
    {
        private readonly PlantingSettings _settings;
        private readonly int _tools;
        private bool _toolTouched;
        private bool _glovesMissed;
        private PlantingMistake _pending;

        public PlantingJob(PlantingSettings settings, int tools = 2)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (tools < 1) throw new ArgumentOutOfRangeException(nameof(tools), "Se guarda al menos una herramienta.");
            _tools = tools;
            IsBagged = true;
        }

        public PlantingStage Stage { get; private set; } = PlantingStage.Zone;
        /// <summary>Metros de cinta que han salido, hasta la distancia de siembra.</summary>
        public double TapeMeters { get; private set; }
        public bool IsTapeAnchored { get; private set; }
        public bool IsBagged { get; private set; }
        public bool GlovesWorn { get; private set; }
        /// <summary>Herramientas ya guardadas en su silueta.</summary>
        public int Stored { get; private set; }

        // ---------- Guantes ----------

        /// <summary>Al tomar una herramienta. Solo la primera se juzga; las demás devuelven <see cref="GloveCheck.None"/>.</summary>
        public GloveCheck TouchTool()
        {
            if (_toolTouched) return GloveCheck.None;
            _toolTouched = true;
            _glovesMissed = !GlovesWorn;
            return GlovesWorn ? GloveCheck.Worn : GloveCheck.Missing;
        }

        /// <summary>Se puso los guantes. Verdadero si corrige haber tomado una herramienta sin ellos.</summary>
        public bool WearGloves()
        {
            if (GlovesWorn) return false;
            GlovesWorn = true;
            bool corrects = _glovesMissed;
            _glovesMissed = false;
            return corrects;
        }

        // ---------- Zona, cinta y estaca ----------

        public PlantingMistake ChooseZone(SoilPlot plot)
        {
            if (Stage != PlantingStage.Zone) return PlantingMistake.None;
            switch (plot)
            {
                case SoilPlot.Stony: return Refuse(PlantingMistake.Stony);
                case SoilPlot.Waterlogged: return Refuse(PlantingMistake.Waterlogged);
                default:
                    _pending = PlantingMistake.None;
                    Stage = PlantingStage.Tape;
                    return PlantingMistake.None;
            }
        }

        /// <summary>La cinta sale mientras la persona apunta al cafeto. Verdadero solo en el momento en que llega y se ancla.</summary>
        public bool Extend(double seconds)
        {
            if (Stage != PlantingStage.Tape || IsTapeAnchored || seconds <= 0.0) return false;
            TapeMeters = Math.Min(_settings.spacing, TapeMeters + seconds * _settings.tapeSpeed);
            if (TapeMeters < _settings.spacing) return false;
            IsTapeAnchored = true;
            return true;
        }

        public PlantingMistake DriveStake()
        {
            if (Stage != PlantingStage.Tape) return PlantingMistake.None;
            if (!IsTapeAnchored) return Refuse(PlantingMistake.ShortTape);
            Stage = PlantingStage.Drill;
            return PlantingMistake.None;
        }

        // ---------- Hoyo y plántula ----------

        /// <summary>El barreno llegó a la marca.</summary>
        public void Drilled()
        {
            if (Stage == PlantingStage.Drill) Stage = PlantingStage.Seedling;
        }

        /// <summary>Verdadero si le quitó la bolsa ahora.</summary>
        public bool Unbag()
        {
            if (!IsBagged) return false;
            IsBagged = false;
            return true;
        }

        public PlantingMistake PlaceSeedling()
        {
            if (Stage == PlantingStage.Drill) return Refuse(PlantingMistake.Shallow);
            if (Stage != PlantingStage.Seedling) return PlantingMistake.None;
            if (IsBagged) return Refuse(PlantingMistake.Bagged);
            Stage = PlantingStage.Cover;
            return PlantingMistake.None;
        }

        public void Cover()
        {
            if (Stage == PlantingStage.Cover) Stage = PlantingStage.Record;
        }

        // ---------- Planilla y guardado ----------

        public PlantingMistake Record(bool correct)
        {
            if (Stage != PlantingStage.Record) return PlantingMistake.None;
            if (!correct) return Refuse(PlantingMistake.WrongRecord);
            Stage = PlantingStage.Store;
            return PlantingMistake.None;
        }

        /// <summary>Una herramienta llegó a su silueta. Sucia se rechaza.</summary>
        public PlantingMistake Store(bool clean)
        {
            if (Stage != PlantingStage.Store) return PlantingMistake.None;
            if (!clean) return Refuse(PlantingMistake.Dirty);
            CountStored();
            return PlantingMistake.None;
        }

        // ---------- Error definitivo ----------

        /// <summary>El último rechazo quedó definitivo: se da por hecho lo que pedía y se sigue. La zona no apta no cambia.</summary>
        public void Overrule()
        {
            PlantingMistake pending = _pending;
            _pending = PlantingMistake.None;
            switch (pending)
            {
                case PlantingMistake.ShortTape when Stage == PlantingStage.Tape:
                    TapeMeters = _settings.spacing;
                    IsTapeAnchored = true;
                    Stage = PlantingStage.Drill;
                    break;
                case PlantingMistake.Shallow when Stage == PlantingStage.Drill:
                case PlantingMistake.Bagged when Stage == PlantingStage.Seedling:
                    IsBagged = false;
                    Stage = PlantingStage.Cover;
                    break;
                case PlantingMistake.WrongRecord when Stage == PlantingStage.Record:
                    Stage = PlantingStage.Store;
                    break;
                case PlantingMistake.Dirty when Stage == PlantingStage.Store:
                    CountStored();
                    break;
            }
        }

        private PlantingMistake Refuse(PlantingMistake mistake)
        {
            _pending = mistake;
            return mistake;
        }

        private void CountStored()
        {
            Stored++;
            if (Stored >= _tools) Stage = PlantingStage.Done;
        }
    }
}
