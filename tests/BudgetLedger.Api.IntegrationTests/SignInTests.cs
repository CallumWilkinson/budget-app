using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class SignInTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private const string _newPassword = "battery staple correct";

    private const string _refusal = "That email and password don't match, or there were too many tries. Wait 5 minutes and try again.";

    [Fact]
    public async Task Given_ANewUser_When_TheySignUp_Then_TheyAreSignedIn()
    {
        // Given
        var email = NewEmail();

        // When
        using var browser = await SignUpAsync(email);

        // Then
        (await GetAsync<SignedInRow>(browser, "auth/me")).Should().Be(new SignedInRow(email));
    }

    [Fact]
    public async Task Given_AUser_When_TheySignInOnAnotherDevice_Then_TheySeeTheSameBudget()
    {
        // Given
        var email = NewEmail();
        using var phone = await SignUpAsync(email);
        await OpenAccountAsync(phone, "Everyday", 100_00);
        using var laptop = NewBrowser();

        // When
        await DoAsync(laptop, "auth/login", new { email = email.ToUpperInvariant(), password = Password });

        // Then
        (await GetAsync<AccountRow[]>(laptop, "accounts")).Should().Equal(new AccountRow("Everyday", 100_00));
    }

    [Theory]
    [InlineData("accounts")]
    [InlineData("budget/2026-01")]
    [InlineData("entries/2026-01")]
    [InlineData("auth/me")]
    public async Task Given_NobodySignedIn_When_PrivateDataIsRequested_Then_ItIsRefused(string path)
    {
        // Given
        using var browser = NewBrowser();

        // When
        var status = await GetStatusAsync(browser, path);

        // Then
        status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_ASignedInUser_When_TheySignOut_Then_TheirDataIsPrivateAgain()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        await DoAsync(browser, "auth/logout", new { });

        // Then
        (await GetStatusAsync(browser, "accounts")).Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_TwoDevices_When_ThePasswordIsChangedOnOne_Then_OnlyTheOtherIsSignedOut()
    {
        // Given
        var email = NewEmail();
        using var phone = await SignUpAsync(email);
        using var laptop = NewBrowser();
        await DoAsync(laptop, "auth/login", new { email, password = Password });

        // When
        await ChangePasswordAsync(phone, Password, _newPassword);

        // Then
        new[] { await GetStatusAsync(phone, "accounts"), await GetStatusAsync(laptop, "accounts") }
            .Should().Equal(HttpStatusCode.OK, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_WrongGuessesAtTheSameMoment_When_ThePasswordIsChanged_Then_TheNewOneWorks()
    {
        // Given
        var email = NewEmail();
        using var phone = await SignUpAsync(email);
        using var stranger = NewBrowser();
        var guesses = Enumerable.Range(1, 3).Select(guess => SendForStatusAsync(stranger, "auth/login", new { email, password = $"wrong password {guess}" }));

        // When
        await Task.WhenAll([ChangePasswordAsync(phone, Password, _newPassword), .. guesses]);

        // Then
        (await SendForStatusAsync(stranger, "auth/login", new { email, password = _newPassword })).Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Given_AChangedPassword_When_SigningInWithTheNewOne_Then_ItWorks()
    {
        // Given
        var email = NewEmail();
        using var phone = await SignUpAsync(email);
        await ChangePasswordAsync(phone, Password, _newPassword);
        using var laptop = NewBrowser();

        // When
        var status = await SendForStatusAsync(laptop, "auth/login", new { email, password = _newPassword });

        // Then
        status.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("wrong password here", _newPassword, "Incorrect password.")]
    [InlineData(Password, "too short", "Passwords must be at least 12 characters.")]
    public async Task Given_AMistake_When_ChangingThePassword_Then_ItIsRefusedWithTheReason(string current, string replacement, string reason)
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var answer = await ChangePasswordAsync(browser, current, replacement);

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, reason));
    }

    [Fact]
    public async Task Given_AWrongPassword_When_SigningIn_Then_ItIsRefused()
    {
        // Given
        var email = NewEmail();
        using var owner = await SignUpAsync(email);
        using var stranger = NewBrowser();

        // When
        var answer = await SendForAnswerAsync(stranger, "auth/login", new { email, password = "wrong password here" });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.Unauthorized, _refusal));
    }

    [Fact]
    public async Task Given_AnUnknownEmail_When_SigningIn_Then_TheAnswerIsTheSameAsForAWrongPassword()
    {
        // Given
        using var stranger = NewBrowser();

        // When
        var answer = await SendForAnswerAsync(stranger, "auth/login", new { email = NewEmail(), password = Password });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.Unauthorized, _refusal));
    }

    [Fact]
    public async Task Given_FiveWrongPasswords_When_TheRightOneIsTried_Then_TheAccountIsLocked()
    {
        // Given
        var email = NewEmail();
        using var owner = await SignUpAsync(email);
        using var stranger = NewBrowser();

        for (var guess = 1; guess <= 5; guess++)
        {
            await SendForStatusAsync(stranger, "auth/login", new { email, password = $"wrong password {guess}" });
        }

        // When
        var status = await SendForStatusAsync(stranger, "auth/login", new { email, password = Password });

        // Then
        status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_ManyWrongPasswordsAtOnce_When_TheRightOneIsTried_Then_TheAccountIsLocked()
    {
        // Given
        var email = NewEmail();
        using var owner = await SignUpAsync(email);
        using var stranger = NewBrowser();
        await Task.WhenAll(Enumerable.Range(1, 30).Select(guess => SendForStatusAsync(stranger, "auth/login", new { email, password = $"wrong password {guess}" })));

        // When
        var status = await SendForStatusAsync(stranger, "auth/login", new { email, password = Password });

        // Then
        status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_AnEmailWithAnApostrophe_When_SigningUp_Then_ItIsAccepted()
    {
        // Given
        var email = $"o'brien+{NewEmail()}";

        // When
        using var browser = await SignUpAsync(email);

        // Then
        (await GetAsync<SignedInRow>(browser, "auth/me")).Should().Be(new SignedInRow(email));
    }

    [Fact]
    public async Task Given_AnEmailTheDatabaseCannotStore_When_SigningIn_Then_ItIsRefused()
    {
        // Given
        using var stranger = NewBrowser();

        // When
        var status = await SendForStatusAsync(stranger, "auth/login", new { email = "a\0b@example.com", password = Password });

        // Then
        status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_AnEmailWithAnAccount_When_SignedUpAgain_Then_ItIsRefused()
    {
        // Given
        var email = NewEmail();
        using var owner = await SignUpAsync(email);
        using var stranger = NewBrowser();

        // When
        var answer = await SendForAnswerAsync(stranger, "auth/register", new { email, password = Password });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "That email already has an account. Sign in instead."));
    }

    [Fact]
    public async Task Given_TheSameNewEmail_When_SignedUpManyTimesAtOnce_Then_OnlyOneSucceeds()
    {
        // Given
        var email = NewEmail();
        using var browser = NewBrowser();

        // When
        var statuses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SendForStatusAsync(browser, "auth/register", new { email, password = Password })));

        // Then
        statuses.Should().BeEquivalentTo(
        [
            HttpStatusCode.NoContent,
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.UnprocessableEntity,
            HttpStatusCode.UnprocessableEntity,
        ]);
    }

    [Theory]
    [InlineData("not-an-email", Password, "Enter a valid email address.")]
    [InlineData("\u212Aelvin@example.com", Password, "Enter a valid email address.")]
    [InlineData("a\uFFFEb@example.com", Password, "Enter a valid email address.")]
    [InlineData("someone@example.com", "too short", "Passwords must be at least 12 characters.")]
    public async Task Given_InvalidDetails_When_SigningUp_Then_ItIsRefusedWithTheReason(string email, string password, string reason)
    {
        // Given
        using var browser = NewBrowser();

        // When
        var answer = await SendForAnswerAsync(browser, "auth/register", new { email, password });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, reason));
    }

    private sealed record SignedInRow(string Email);
}
