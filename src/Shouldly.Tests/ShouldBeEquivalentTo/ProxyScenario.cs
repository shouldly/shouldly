namespace Shouldly.Tests.ShouldBeEquivalentTo;

// A proxy is a class made at run time that derives from the class it stands in for, and is compared as that class. EF
// Core's lazy-loading proxies add a public LazyLoader, with nothing in it to compare (#1540).
public class ProxyScenario
{
    private static readonly Type CustomerProxyType = RuntimeType.Deriving(typeof(Customer), "CustomerProxy", "LazyLoader", typeof(Loader));
    private static readonly Type OrderProxyType = RuntimeType.Deriving(typeof(Order), "OrderProxy", "LazyLoader", typeof(Loader));
    private static readonly Type OwnEqualityProxyType = RuntimeType.Deriving(typeof(PrivateState), "PrivateStateProxy", "LazyLoader", typeof(Loader));

    [Fact]
    public void ShouldPassWhenTwoProxiesHoldTheSameData() =>
        CustomerProxy("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Homer", quantity: 1));

    [Fact]
    public void ShouldPassWhenListsOfProxiesHoldTheSameDataInAnyOrder() =>
        new List<Customer> { CustomerProxy("Homer", quantity: 1), CustomerProxy("Marge", quantity: 2) }.ShouldBeEquivalentTo(
            new List<Customer> { CustomerProxy("Marge", quantity: 2), CustomerProxy("Homer", quantity: 1) },
            new EquivalencyOptions { IgnoreOrder = true });

    [Fact]
    public void ShouldPassWhenAProxyAndAPlainObjectHoldTheSameData()
    {
        CustomerProxy("Homer", quantity: 1).ShouldBeEquivalentTo(PlainCustomer("Homer", quantity: 1));
        PlainCustomer("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Homer", quantity: 1));
    }

    [Fact]
    public void ShouldFailWithOnlyTheDataThatDiffers() =>
        Verify.ShouldFail(() =>
            CustomerProxy("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Homer", quantity: 2), "Some additional context"));

    [Fact]
    public void ShouldFailWhenAPlainObjectDiffersFromAProxy()
    {
        var exception = Should.Throw<ShouldAssertException>(() =>
            PlainCustomer("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Marge", quantity: 1)));

        exception.Message.ShouldContain("Name");
        exception.Message.ShouldNotContain("LazyLoader");
    }

    // The class has no public members, so it is compared by its own equality, and so is a proxy for it.
    [Fact]
    public void ShouldCompareAProxyByTheOwnEqualityOfTheClassItStandsInFor()
    {
        PrivateStateProxy(1).ShouldBeEquivalentTo(PrivateStateProxy(1));
        Should.Throw<ShouldAssertException>(() => PrivateStateProxy(1).ShouldBeEquivalentTo(PrivateStateProxy(2)));
    }

    private static Customer CustomerProxy(string name, int quantity)
    {
        var customer = (Customer)RuntimeType.Create(CustomerProxyType, "LazyLoader", new Loader());
        var order = (Order)RuntimeType.Create(OrderProxyType, "LazyLoader", new Loader());
        return Fill(customer, name, order, quantity);
    }

    private static Customer PlainCustomer(string name, int quantity) =>
        Fill(new(), name, new(), quantity);

    private static Customer Fill(Customer customer, string name, Order order, int quantity)
    {
        customer.Name = name;
        order.Quantity = quantity;
        order.Customer = customer;
        customer.Orders.Add(order);
        return customer;
    }

    private static PrivateState PrivateStateProxy(int state)
    {
        var proxy = (PrivateState)RuntimeType.Create(OwnEqualityProxyType, "LazyLoader", new Loader());
        proxy.Set(state);
        return proxy;
    }

    public class Customer
    {
        public string? Name { get; set; }
        public ICollection<Order> Orders { get; } = new List<Order>();
    }

    public class Order
    {
        public int Quantity { get; set; }
        public Customer? Customer { get; set; }
    }

    public class PrivateState
    {
        private int _state;

        public void Set(int state) => _state = state;

        public override bool Equals(object? obj) => obj is PrivateState other && other._state == _state;

        public override int GetHashCode() => 0;
    }

    public class Loader;
}
