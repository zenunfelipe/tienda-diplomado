public class Pedido
{
    public Guid Id { get; private set; }
    public string ClienteDNI { get; private set; }
    public string Nombre { get; private set; }
    public string Direccion { get; private set; }
    public string FormaPago { get; private set; }
    public decimal Total { get; private set; }
    public string Estado { get; private set; }

    protected Pedido() 
    {
        ClienteDNI = string.Empty;
        Nombre = string.Empty;
        Direccion = string.Empty;
        FormaPago = string.Empty;
        Estado = string.Empty;
    }

    public virtual ICollection<PedidoDetalle> PedidoDetalles { get; private set; } = new List<PedidoDetalle>();

    public Pedido(string clienteDNI, string nombre, string direccion, string formaPago, decimal total, string estado)
    {
        Id = Guid.NewGuid();
        ClienteDNI = !string.IsNullOrWhiteSpace(clienteDNI) ? clienteDNI : throw new ArgumentException("DNI inválido");
        Nombre = !string.IsNullOrWhiteSpace(nombre) ? nombre : throw new ArgumentException("Nombre inválido");
        Direccion = !string.IsNullOrWhiteSpace(direccion) ? direccion : throw new ArgumentException("Dirección inválida");
        FormaPago = !string.IsNullOrWhiteSpace(formaPago) ? formaPago : throw new ArgumentException("Forma de pago inválida");
        Total = total < 0 ? throw new ArgumentException("Total inválido") : total;
        Estado = !string.IsNullOrWhiteSpace(estado) ? estado : throw new ArgumentException("Estado inválido");
    }

    public void CalcularTotal()
    {
        Total = PedidoDetalles?.Sum(d => d.Total) ?? 0;
    }
}