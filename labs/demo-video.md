# Video of the demo lab

The plan to record [demo](demo/) for YouTube, in about 8 minutes.
The setup is not in the video, and each lab step plays without a cut.

## Prepare

1. Start the lab, and keep it:

   ```bash
   task lab:verify KEEP=1 STEPS=1
   ```

   The last lines show the address of the launcher and its login.
   **Start** in the launcher opens a new lab, and its first step takes one to two minutes.
2. Run the step **Setup** in this new lab, then stop on the slide **Terraform Backend MongoDB**.
3. Set the browser to 1920x1080 and full screen, with the dark theme, and close the notifications.
4. Say the text once without recording, and measure the time.

A recording without a voice is also possible, to speak over it later:

```bash
task lab:record OUT=$HOME/tfbackend-demo.webm
```

It contains the setup, so the video starts at the introduction.

## Text

The times are targets.
A slide that is not in the table stays on the screen for two or three seconds.

Time | Screen                                   | Text to say
-----|------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
0:00 | Title                                    | "Terraform has a memory, the state. By default, it is a file on one laptop. This video shows why this is a problem for a team, and how to solve it with MongoDB."
0:20 | Why: one file does not work for a team   | "Alice creates a shop. Bob receives the code, but not the state. So Terraform wants to create the shop again."
0:50 | Why: the state is also an inventory      | "The state also knows everything that is running. This is a database, but we keep it in a closed file."
1:10 | How: two standards and one small service | "The backend is one container. On one side, it speaks the HTTP protocol of Terraform. On the other side, it writes in MongoDB. Other programs can query the states."
1:40 | How: one change, step by step            | "Terraform takes a lock, reads the state, makes the change, writes the new state, and gives the lock back. During this time, Bob is refused."
2:05 | Lab: A state on one laptop               | "Alice applies: three resources. Bob asks for a plan: three to create, and the shop is already running. He applies, and it fails."
2:50 | Lab: Start the backend                   | "Two containers, some indexes, and one login for each person. Alice and Bob are in the team web, and Carol is in the team data."
3:30 | Lab: Move the state                      | "One small file, one command, and the state is in MongoDB. Now Bob asks for the plan again: no changes."
4:20 | Lab: Two changes at once                 | "Alice starts an upgrade and reads the plan. Bob tries too, and Terraform shows him who has the lock."
5:10 | Lab: Query all the states                | "Two projects, one question: who still uses nginx 1.30? One query, and the answer is the blog."
5:50 | Lab: Who can read a state                | "Carol has a correct password, but another team: 401. And a warning: the state contains secrets, so the database needs protection too."
6:20 | Start from the need of the team          | "This is not the answer for everybody. For one cloud and no question about the states, a bucket is enough."
6:50 | The strengths, then what is good to know | "The states become data, there is no plugin, it runs in any place, and it is easy to leave. Two things are good to know: keep a backup of MongoDB, and protect the database."
7:30 | How to start                             | "Start it on a laptop, move one test project, and ask a colleague for a plan. The links are under the video."

## Publish

Field       | Value
------------|-----------------------------------------------------------------------------------------------------------------
Title       | Share, lock and query the Terraform state with MongoDB
Description | Why a Terraform state on a laptop fails for a team, and how to store it in MongoDB with an open source backend.
Links       | <https://tfbackend-mongodb.devpro.fr> and <https://github.com/devpro/terraform-backend-mongodb>
Tags        | terraform, opentofu, mongodb, devops, infrastructure as code
Chapters    | One line for each time of the final video, and the first one must be `0:00`

## Check before the publication

- The text of the terminal is readable at 1080p on a laptop.
- The passwords on the screen are only those of the lab, which are random and disappear with the machine.
- No notification, no other tab and no personal name is visible.
- Each figure in the voice is the same on the screen.

sidelab's `docs/courses.md` shows how to make a contact sheet of a recording, in **Checking a recording**.
