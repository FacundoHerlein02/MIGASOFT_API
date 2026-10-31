namespace ApiWeb.Time
{
    public sealed class ZonaHoraria(TimeZoneInfo zona) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => zona;
    }    
}
