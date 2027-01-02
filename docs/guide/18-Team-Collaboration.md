# Working with a team: people and the assistant in the same workspace

AgentBridge is not only your own assistant. It can be a **member of a team** in **Team To Do**, the free collaborative task manager for Windows, Android and iOS, where people assign tasks, comment and chat with the assistant — and where the assistant reports what it did. Team To Do is *trustless*: the identity and the keys stay on the devices, the messages travel encrypted through a blind router, and there is no Google or Firebase account behind it.

## Adding the assistant to the team

1. Install the **PhoneMissionTool** plugin in AgentBridge (it is the plugin that also carries the telephone and the team side) and switch it on.
2. In the AgentBridge terminal type `/toolsetup` and choose the Team To Do entry; it shows a QR code.
3. In Team To Do open the QR scanner, scan the code and confirm. The assistant becomes a contact and an active member of your teams.

The contact is named after the role the assistant plays toward the boss — *Steward* by default, or the name written in the mission. From then on the app and the assistant stay in touch through the router; if the router is unreachable the assistant keeps its updates queued and sends them when it reconnects.

## Assigning work to the assistant

A task you assign to the assistant in Team To Do is copied into the assistant's own task list with the same title and description, and the assistant works on it when its time comes (the guide *Tasks the assistant handles on its own*). The results go back to the team:

- at the end of every run the assistant writes a comment with what the task now says;
- when the work is done it posts the outcome and completes the Team To Do task with that note;
- if a run fails, it posts the reason;
- the files of the task are attached to the Team To Do task the first time they are seen and again only when they change.

The lifecycle stays in the app: if you cancel, archive or transfer the task, or remove the assistant, its local copy follows; if you reject the completion, the task reopens with your reason. The assistant cannot pause, rename or make a mirrored task recurring: the scheduling and the scope remain your decision.

## Chatting with the assistant

A message you send to the assistant is added to the open task (or opens a new one) and gets a short reply in your language. The boss can ask about any open task and the last two closed ones; another member of the team only about the tasks that concern them; a message from someone the assistant does not know is ignored.

## Organising the work

- **Teams with roles** (owner, admin, member), invite links, and two ways of working: **Simple** (direct assignment) and **Workflow** (inbox, acceptance, approval, rework, with escalation after three reworks).
- **Projects** with a code, a manager, a status, a period and a progress bar; tasks belong to a project; task templates are available.
- **Tasks** with due date and time, start date, priority, estimated minutes, multi-assignee state, checklist, comments with mentions, attachments, voice notes, a stopwatch, reminders, recurring tasks and **reference contacts** — the people the task is about, which the assistant turns into phone numbers from its address book.
- **Calendar and reports**: month and week views, my tasks or the whole team, progress and minutes per project, open, completed, overdue, on-time and late tasks per member; tasks can be exported as `.ics` for any calendar.
- **Employee mode**: a PIN limits a device to executing its assignments; creating or assigning tasks, lists, projects, broadcasts and Thank You points are disabled until the boss unlocks it.
- **Thank You points** from 1 to 5 with a reputation flower, daily totals for the assignee.

## At the station and on the phone

Two more faces of the same assistant complete the workplace, each a separate application of the family:

- **Operator Panel** — the app at the work station (in a browser, as a Windows or Linux desktop program, or on an Android tablet). The **OperatorPanelTool** plugin sends the production job — steps, station, quantities — and the operator flags what is done or scrapped and completes the work; every flag goes back into the task. Machines with OPC UA feed live counters and can be commanded; on a machine without it the panel shows manual counters. The panels are built and changed by a coding assistant inside Operator Panel, with versions and rollback. A station pairs with the host by scanning the QR code that `/toolsetup` shows, or by finding it on the local network, and it reuses the model already configured in AgentBridge.
- **PhoneMission** — the bridge that owns a phone line. It answers or places calls with a mission character, keeps a contact card for every person updated after each call, and hands the finished conversation to the assistant, which decides whether it becomes a task. A caller claiming to be the superior must state the access word, and the open tasks about the caller are handed to the next call, so the person who answers the phone already knows what is pending.

Those two applications are not part of the AgentBridge archive: they are separate programs published by Graphene-Lab, installed alongside it.
