using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Способ формирования индивидуального серийного номера в заказе СУЗ.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OmsSerialNumberType
    {
        /// <summary>
        /// Самостоятельно: номера передаются в <see cref="OmsCisOrderProductCreatingModel.SerialNumbers"/>.
        /// </summary>
        SELF_MADE,

        /// <summary>
        /// Оператором ГИС МТ.
        /// </summary>
        OPERATOR
    }
}
