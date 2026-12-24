using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EkipGorevApi.Data;

// SQLite saat dilimi bilgisi saklamaz. Okunan zamanları UTC olarak işaretlemezsek
// JSON çıktısında "Z" eki olmaz ve istemci bunları yerel saat sanabilir.
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
