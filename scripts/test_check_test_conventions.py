"""Examples that check_test_conventions.py must accept or refuse. Run by scripts/check.sh conventions."""
import unittest

from check_test_conventions import check_csharp, check_typescript


def csharp(then: str, name: str = "Given_A_When_B_Then_C", before: str = "", signature: str = "void", outside: str = "") -> str:
    return f"""
public sealed class ExampleTests
{{
    [Fact]
    public {signature} {name}()
    {{
        // Given
        var money = new Money(1);{before}

        // When
        var act = () => money.Cents;

        // Then
        {then}
    }}
{outside}
}}
"""


def typescript(then: str, title: str = "Given a, When b, Then c", before: str = "", outside: str = "") -> str:
    return f"""
import {{ expect, test }} from '@playwright/test';
{outside}
test('{title}', async () => {{
  // Given
  const value = 1;{before}

  // When
  const result = value + 1;

  // Then
  {then}
}});
"""


CSHARP_GOOD = {
    "plain assertion": csharp("money.Cents.Should().Be(1);"),
    "chained over lines": csharp('act.Should().Throw<ArgumentException>()\n            .WithMessage("a;b{")\n            .WithParameterName("x");'),
    "awaited assertion": csharp("await act.Should().ThrowAsync<InvalidOperationException>();", signature="async Task"),
    "lambda and comparison in the value": csharp("values.Where(v => v.Cents == 1 && v.Cents <= 2).Should().BeEmpty();"),
    "comment markers in a string": csharp('new Uri("http://localhost/{a").Should().NotBeNull();'),
    "paging option named Skip": csharp("new Query { Skip = 20 }.Skip.Should().Be(20);"),
    "null-conditional inside the value": csharp("(maybe?.Cents).Should().BeNull();"),
    "awaited expected value": csharp("saved.Should().Be(await session.LoadAsync<Budget>(id));", signature="async Task"),
    "lambda with its own return": csharp("act.Should().Throw<Exception>();", before="\n        Func<int> next = () => { return 1; };"),
    "paging option in a list": csharp("result.Should().BeEmpty();", before="\n        List<Query> queries =\n        [\n            new() { Skip = 20 },\n        ];"),
    "local function with a return": csharp("act.Should().Throw<Exception>();", before="\n        int Next()\n        {\n            return 1;\n        }"),
    "architecture rule": csharp("result.FailingTypeNames.Should().BeNullOrEmpty();", before="\n        var result = types.Should().BeSealed().GetResult();"),
    "task awaited where it is checked": csharp("(await budget).Should().BeNull();", before="\n        var budget = session.LoadAsync<Budget>(id);"),
    "variable awaited": csharp("budget.Should().BeNull();", before="\n        var budget = Parse(await session.LoadAsync<Budget>(id));"),
    "tuple return type": csharp("money.Cents.Should().Be(1);", signature="Task<(int, int)>"),
}
CSHARP_BAD = {
    "wrong name": (csharp("money.Cents.Should().Be(1);", name="Works"), "name must be"),
    "no assertion": (csharp("_ = money;"), "has 0"),
    "assertion only in a comment": (csharp("// money.Cents.Should().Be(1);"), "has 0"),
    "assertion only in a string": (csharp('Log("money.Should()");'), "has 0"),
    "two assertions": (csharp("money.Cents.Should().Be(1);\n        money.Cents.Should ().Be(1);"), "has 2"),
    "early return": (csharp("money.Cents.Should().Be(2);", before="\n        if (money.Cents == 1)\n        {\n            return;\n        }"), "return early"),
    "swallowed": (csharp("try\n        {\n            money.Should().Be(2);\n        }\n        catch (Exception)\n        {\n        }"), "try or catch"),
    "discarded task": (csharp("_ = act.Should().ThrowAsync<InvalidOperationException>();"), "plain statement"),
    "task not awaited": (csharp("act.Should().ThrowAsync<InvalidOperationException>();"), "must be awaited"),
    "lambda never called": (csharp("var check = () => money.Should().Be(2);"), "plain statement"),
    "inside an if block": (csharp("if (money.Cents == 5)\n        {\n            money.Should().Be(2);\n        }"), "nested"),
    "null-conditional": (csharp("maybe?.Cents.Should().Be(2);"), "when a value is null"),
    "null-conditional index": (csharp("events?[0].Should().Be(money);"), "when a value is null"),
    "variable not awaited": (csharp("budget.Should().NotBeNull();", before="\n        var budget = session.LoadAsync<Budget>(id);"), "must be awaited before"),
    "query not awaited": (csharp("budget.Should().NotBeNull();", before="\n        var budget = Budgets().Where(b => b.Id == id).FirstOrDefaultAsync();"), "must be awaited before"),
    "tests in an abstract class": (csharp("result.Should().Be(1);").replace("sealed class", "abstract class"), "abstract class"),
    "value not awaited": (csharp("session.LoadAsync<Budget>(id).Should().NotBeNull();"), "must be awaited before"),
    "local function never called": (csharp("static void IsFive(Money m) => m.Cents.Should().Be(5);\n        events.ForEach(IsFive);"), "plain statement"),
    "architecture rule never checked": (csharp("_ = types.Should().BeSealed().GetResult();"), "has 0"),
    "nothing checked": (csharp("money.Cents.Should();"), "checks nothing"),
    "inside a loop lambda": (csharp("events.ForEach(e => e.Cents.Should().Be(5));"), "nested"),
    "early return with a value": (csharp("money.Cents.Should().Be(2);", before="\n        if (money.Cents == 1)\n        {\n            return Task.CompletedTask;\n        }"), "return early"),
    "before Then": (csharp("_ = money;", before="\n        money.Should().Be(1);"), "after // Then"),
    "compiled out": (csharp("money.Should().Be(1);\n#if NEVER\n#endif"), "#if"),
    "xUnit Assert": (csharp("money.Should().Be(1);\n        Assert.True(true);"), "Assert."),
    "assertion scope": (csharp("using var scope = new AssertionScope();\n        money.Should().Be(1);"), "AssertionScope"),
    "assertion in a helper": (csharp("money.Should().Be(1);", outside="    private static void Check(Money m) => m.Should().Be(1);"), "outside a test"),
    "section missing": (csharp("money.Should().Be(1);").replace("// When", "// Act"), "one // Given"),
    "sections out of order": (csharp("money.Should().Be(1);").replace("// Given", "// X").replace("// When", "// Given").replace("// X", "// When"), "one // Given"),
    "skipped": (csharp("money.Should().Be(1);").replace("[Fact]", '[Fact(Skip = "later")]'), "Skip ="),
    "custom test attribute": (csharp("money.Should().Be(1);").replace("[Fact]", "[SkippableFact]"), "mark tests with"),
}
TYPESCRIPT_GOOD = {
    "plain assertion": typescript("expect(result).toBe(2);"),
    "awaited assertion": typescript("await expect(page.getByText('a;b{')).toBeVisible();"),
    "asymmetric matcher": typescript("expect(result).toEqual(expect.any(Number));"),
    "regular expressions": typescript("expect(/^\\d+$/.test('1')).toBe(true);", before="\n  await page.route(/\\/api\\/x/, async (route) => {\n    if (value) {\n      return;\n    }\n    await route.abort();\n  });"),
    "caught error is the value": typescript("expect(error).toBe(3);", before="\n  const error = await load().catch((e: unknown) => e);"),
    "mock with a return": typescript("expect(result).toBe(2);", before="\n  const load = vi.fn(function () {\n    return 1;\n  });"),
    "Playwright fixtures": typescript("expect(result).toBe(2);").replace("{ expect, test }", "{ expect, test as base }"),
    "URL in a string": typescript("expect('http://localhost').toBe('http://localhost');"),
}
TYPESCRIPT_BAD = {
    "wrong title": (typescript("expect(result).toBe(2);", title="works"), "title must read"),
    "no assertion": (typescript("result.toString();"), "has 0"),
    "assertion only in a comment": (typescript("// expect(result).toBe(2);"), "has 0"),
    "two assertions": (typescript("expect(result).toBe(2);\n  expect(result).toBe(2);"), "has 2"),
    "soft assertion": (typescript("expect(result).toBe(2);\n  expect.soft(result).toBe(3);"), "expect.soft"),
    "early return": (typescript("expect(result).toBe(3);", before="\n  if (value) {\n    return;\n  }"), "return early"),
    "swallowed": (typescript("try {\n    expect(result).toBe(3);\n  } catch {\n    // hidden\n  }"), "try or catch"),
    "discarded promise": (typescript("void expect(load()).resolves.toBe(3);"), "plain statement"),
    "promise not awaited": (typescript("expect(load()).rejects.toThrow();"), "must be awaited"),
    "retried until it passes": (typescript("expect(result).toBe(2);", outside="test.describe.configure({ retries: 5 });"), "retries:"),
    "retried by a setting": (typescript("expect(result).toBe(2);", outside="vi.setConfig({ retry: 5 });"), "retry:"),
    "not null, for a forgotten promise": (typescript("expect(load()).not.toBe(null);"), "almost any value"),
    "passes for a forgotten promise": (typescript("expect(load()).toBeTruthy();"), "almost any value"),
    "failure caught": (typescript("await expect(load()).resolves.toBe(3).catch(() => 0);"), "must not be caught"),
    "body kept elsewhere": (typescript("expect(result).toBe(2);", outside="test('Given x, When y, Then z', openHome);"), "then () => {"),
    "no body, before a real test": (typescript("expect(result).toBe(2);", outside="test('Given x, When y, Then z', () => console.log(1));"), "then () => {"),
    "callback wrapped in another call": (typescript("expect(result).toBe(2);", outside="test('Given x, When y, Then z', later(() => {}));"), "then () => {"),
    "skipped group": (typescript("expect(result).toBe(2);", outside="describe('group', { skip: true }, () => {});"), "skip:"),
    "nothing checked": (typescript("expect(result);"), "checks nothing"),
    "early return with a value": (typescript("expect(result).toBe(3);", before="\n  if (value) {\n    return undefined;\n  }"), "return early"),
    "skip option": (typescript("expect(result).toBe(2);").replace("async () =>", "{ skip: true }, async () =>"), "skip:"),
    "expected failure": (typescript("expect(result).toBe(3);", before="\n  test.info().fail();"), ".fail("),
    "other assertion": (typescript("expect(result).toBe(2);\n  assert.equal(1, 2);"), "assert."),
    "short-circuited": (typescript("result > 5 && expect(result).toBe(3);"), "plain statement"),
    "callback never called": (typescript("const check = () => { expect(result).toBe(3); };"), "nested"),
    "renamed assertion": (typescript("expect(result).toBe(2);", outside="const check = expect;"), "renames"),
    "renamed test": (typescript("expect(result).toBe(2);").replace("{ expect, test }", "{ expect, test, it as spec }"), "renames"),
    "assertion in a helper": (typescript("expect(result).toBe(2);", outside="function check() { expect(1).toBe(1); }"), "outside a test"),
    "section missing": (typescript("expect(result).toBe(2);").replace("// Given", "// Setup"), "one // Given"),
    "focused": (typescript("expect(result).toBe(2);").replace("test('", "test.only('"), "test.only"),
}


class ExamplesTest(unittest.TestCase):
    def test_good_examples_are_accepted(self) -> None:
        for check, file, examples in ((check_csharp, "Example.cs", CSHARP_GOOD), (check_typescript, "example.spec.ts", TYPESCRIPT_GOOD)):
            for name, source in examples.items():
                with self.subTest(name, checker=check.__name__):
                    self.assertEqual(check(source, file), [])

    def test_bad_examples_are_refused_for_the_right_reason(self) -> None:
        for check, file, examples in ((check_csharp, "Example.cs", CSHARP_BAD), (check_typescript, "example.spec.ts", TYPESCRIPT_BAD)):
            for name, (source, reason) in examples.items():
                with self.subTest(name, checker=check.__name__):
                    self.assertIn(reason, "\n".join(check(source, file)))

    def test_production_code_is_only_checked_for_assertions(self) -> None:
        self.assertEqual(check_typescript("export const isAmount = (text: string) => /^\\d+$/.test(text);", "amount.ts"), [])
        self.assertIn("outside a test file", "".join(check_typescript("export const check = expect;", "helper.ts")))
        self.assertEqual(check_typescript("export const Bills = () => <p>Bills to expect this month</p>;", "Bills.tsx"), [])

    def test_a_file_vitest_never_runs_is_refused(self) -> None:
        self.assertIn("never runs", "".join(check_typescript(typescript("expect(result).toBe(2);"), "web/src/amount.spec.ts")))


if __name__ == "__main__":
    unittest.main()
