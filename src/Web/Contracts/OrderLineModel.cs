using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class OrderLineModel
{
    [Required(ErrorMessage = "Ідентифікатор товару обов'язковий.")]
    [StringLength(50, ErrorMessage = "Ідентифікатор товару — до 50 символів.")]
    public string ProductId { get; set; } = "";

    [Required(ErrorMessage = "Назва товару обов'язкова.")]
    [StringLength(200, ErrorMessage = "Назва товару — до 200 символів.")]
    public string Name { get; set; } = "";

    [Range(typeof(decimal), "0", "79228162514264337593543950335",
        MinimumIsExclusive = true,
        ErrorMessage = "Ціна повинна бути більшою за нуль.")]
    public decimal Price { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Кількість повинна бути більшою за нуль.")]
    public int Quantity { get; set; } = 1;
}