namespace MarketTracker.Domain.Entities;

// BaseEntity = tüm veritabanı varlıklarının ortak atası.
// Her tabloda olan kolonları (Id, oluşturulma/güncellenme zamanı) bir kere burada tanımlıyoruz.
// (İzleme listesi, portföy, alarm, kullanıcı gibi entity'ler sonraki adımlarda bundan türeyecek.)
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
