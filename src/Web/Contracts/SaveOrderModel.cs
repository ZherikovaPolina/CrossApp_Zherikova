using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class SaveOrderModel
{
    [Required(ErrorMessage = "Клієнт обов'язковий.")]
    [StringLength(100, ErrorMessage = "Клієнт — до 100 символів.")]
    public string Customer { get; set; } = "";

    [Required(ErrorMessage = "Дата створення обов'язкова.")]
    public DateTimeOffset? CreatedAt { get; set; } = DateTimeOffset.Now;

    [Required]
    [MinLength(1, ErrorMessage = "Замовлення повинно містити хоча б один товар.")]
    public List<OrderLineModel> Lines { get; set; } = [];
}
