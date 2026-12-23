# Putting the app on the internet

These steps are for Callum, because they need accounts and secrets. They take about 20 minutes on a computer. Prices were checked on 23 December 2026.

## What it costs

| Part | Where | Cost |
| --- | --- | --- |
| The app | [Fly.io Free plan](https://fly.io/pricing.md) | $0 up to US$5 of usage a month. If it never stopped, the app would use US$3.69 in Fly.io's cheapest regions and a little more in Singapore, but it stops when nobody uses it. |
| The database | [Neon Free plan](https://neon.com/docs/introduction/plans) | $0, with 1 GB of storage |

Fly.io needs a card. It has no spending cap: above US$5 in a month it moves you to a paid plan and charges for the usage. Set a reminder to look at the bill after the first week.

## Steps

1. Make an account at [neon.com](https://neon.com). Create a project in the **Singapore** region, press **Connect**, turn **Connection pooling** off, choose **.NET** and copy the connection string. It is a secret: don't paste it into a chat or a file.
2. Make an account at [fly.io](https://fly.io) and add a card.
3. Install flyctl by running [Fly.io's installer](https://docs.fly.io/flyctl/install) in PowerShell:

   ```powershell
   powershell -Command "iwr https://fly.io/install.ps1 -useb | iex"
   ```

   Close PowerShell and open it again, so that it finds the new command. Then run these. Choose your own app name, because it becomes the web address.

   ```powershell
   fly auth login
   fly apps create my-app-name
   fly secrets set --app my-app-name "ConnectionStrings__Budget=PASTE-THE-CONNECTION-STRING-HERE"
   ```

4. Get the code: open [the repository](https://github.com/callumwilkinson/budget-app), press **Code**, then **Download ZIP**, and extract it into your Downloads folder. Then send the app to Fly.io from that folder:

   ```powershell
   cd "$HOME\Downloads\budget-app-main\budget-app-main"
   dir fly.toml
   fly deploy --app my-app-name --ha=false
   ```

   If `dir` can't find `fly.toml`, use `cd` to go to the folder that holds it first.

5. Open `https://my-app-name.fly.dev` on your phone and sign up.

`--ha=false` starts one machine instead of two. Keep it that way: the limits on password guessing are counted on the machine itself.

## If something goes wrong

- `fly logs --app my-app-name` shows what the app is doing.
- `fly releases --app my-app-name --image` lists earlier versions, and `fly deploy --app my-app-name --image <an earlier image>` goes back to one. The data stays in the database.
- `fly scale count 0 --app my-app-name` turns the app off and stops its costs.
