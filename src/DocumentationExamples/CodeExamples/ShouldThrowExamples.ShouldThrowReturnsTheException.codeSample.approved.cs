var exception = Should.Throw<ArgumentNullException>(() => new Person(null!));
exception.ParamName.ShouldBe("firstName");