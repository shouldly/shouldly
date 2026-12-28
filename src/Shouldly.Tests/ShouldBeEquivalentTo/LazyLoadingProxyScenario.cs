using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Shouldly.Tests.ShouldBeEquivalentTo;

// EF Core's lazy-loading proxies derive from the entity and add one public property, an ILazyLoader LazyLoader. It loads
// the entity's data and is none of it, so it isn't compared (#1540).
public class LazyLoadingProxyScenario
{
    [Fact]
    public void ShouldPassWhenTwoProxiesHoldTheSameData() =>
        CustomerProxy("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Homer", quantity: 1));

    [Fact]
    public void ShouldPassWhenListsOfProxiesHoldTheSameDataInAnyOrder() =>
        new List<Customer> { CustomerProxy("Homer", quantity: 1), CustomerProxy("Marge", quantity: 2) }.ShouldBeEquivalentTo(
            new List<Customer> { CustomerProxy("Marge", quantity: 2), CustomerProxy("Homer", quantity: 1) },
            new EquivalencyOptions { IgnoreOrder = true });

    [Fact]
    public void ShouldPassWhenAProxyAndAPlainEntityHoldTheSameData()
    {
        CustomerProxy("Homer", quantity: 1).ShouldBeEquivalentTo(PlainCustomer("Homer", quantity: 1));
        PlainCustomer("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Homer", quantity: 1));
    }

    [Fact]
    public void ShouldFailWithOnlyTheDataThatDiffers() =>
        Verify.ShouldFail(() =>
            CustomerProxy("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Homer", quantity: 2), "Some additional context"));

    [Fact]
    public void ShouldFailWhenAPlainEntityDiffersFromAProxy()
    {
        var exception = Should.Throw<ShouldAssertException>(() =>
            PlainCustomer("Homer", quantity: 1).ShouldBeEquivalentTo(CustomerProxy("Marge", quantity: 1)));

        exception.Message.ShouldContain("Name");
        exception.Message.ShouldNotContain("LazyLoader");
    }

    // Without proxies, EF Core gives a loader to an entity that asks for one in its constructor. An entity that a test
    // makes has none.
    [Fact]
    public void ShouldPassWhenOnlyOneEntityWasGivenALoader() =>
        new Blog(new LazyLoader()) { Title = "News" }.ShouldBeEquivalentTo(new Blog(null) { Title = "News" });

    [Fact]
    public void ShouldStillFailWhenThereIsNothingButALoader() =>
        Should.Throw<ShouldAssertException>(() => new EmptyProxy().ShouldBeEquivalentTo(new EmptyProxy()))
            .Message.ShouldContain("Found no public members to compare on");

    // Only EF Core's own type is recognized, not the name of the member.
    [Fact]
    public void ShouldStillFailWhenAMemberOfAnotherTypeHasNothingToCompare() =>
        Verify.ShouldFail(() =>
            new Lookalike { Id = 1 }.ShouldBeEquivalentTo(new Lookalike { Id = 1 }, "Some additional context"));

    [Fact]
    public void ShouldStillCompareAMemberOfAnotherTypeNamedLazyLoader() =>
        Should.Throw<ShouldAssertException>(() =>
            new NamedLazyLoader { LazyLoader = "a" }.ShouldBeEquivalentTo(new NamedLazyLoader { LazyLoader = "b" }));

    private static Customer CustomerProxy(string name, int quantity)
    {
        var customer = new CustomerProxyType { Name = name };
        customer.Orders.Add(new OrderProxyType { Quantity = quantity, Customer = customer });
        return customer;
    }

    private static Customer PlainCustomer(string name, int quantity)
    {
        var customer = new Customer { Name = name };
        customer.Orders.Add(new Order { Quantity = quantity, Customer = customer });
        return customer;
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

    [GenerateEquivalencyShape]
    public class CustomerProxyType : Customer
    {
        public ILazyLoader LazyLoader { get; set; } = new LazyLoader();
    }

    [GenerateEquivalencyShape]
    public class OrderProxyType : Order
    {
        public ILazyLoader LazyLoader { get; set; } = new LazyLoader();
    }

    public class EmptyProxy
    {
        public ILazyLoader LazyLoader { get; set; } = new LazyLoader();
    }

    public class Blog(ILazyLoader? lazyLoader)
    {
        public string? Title { get; set; }
        public ILazyLoader? LazyLoader { get; } = lazyLoader;
    }

    public class Lookalike
    {
        public int Id { get; set; }
        public Loader LazyLoader { get; } = new();
    }

    public class Loader;

    public class NamedLazyLoader
    {
        public string? LazyLoader { get; set; }
    }
}
