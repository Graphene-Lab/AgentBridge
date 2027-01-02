# Running the business: ERP, mail and reports

The assistant does not stop at documents and spreadsheets. With the right plugins it reaches the systems a company actually runs on — the ERP, the mailbox, the reports — and keeps working on its own when nobody is at the computer.

## The company's core systems

Two ERPs are supported, each through a plugin you install and switch on:

- **AI ERP** with the **ErpTool** plugin. It is a free, open-source ERP the assistant uses as a normal ERP user, through a protected API: every company rule and permission still applies, and the assistant never writes to the database directly. From one conversation it can run a sales cycle from the quote to the payment, a purchase cycle from the request to the supplier bill, stock transfers, reservations, cycle counts and reports such as sales by customer or the receivables aging.
- **Odoo Community** with the **OdooTool** plugin. Odoo Community is the free, self-hosted edition of Odoo; the plugin's installer brings up PostgreSQL, Odoo 20 Community, AgentBridge and the plugin in one run. The assistant reads and writes customers, products, sales orders, invoices, stock and projects through Odoo's own API, as the Odoo user you configured, so Odoo's access rights and record rules still decide what it may see and do.

Paired with the scheduled tasks (the guide *Tasks the assistant handles on its own*), the routine runs by itself: ask it to invoice in the morning what was delivered the day before, or to tell you what is overdue.

## The mailbox becomes work

When the email account is configured (the guide *Email*), a background pass reads the mailbox while no other work is running. Each new message is examined: a deterministic filter first checks whether the sender is who it claims to be (SPF, DMARC and DKIM) and looks for the signs of a scam; a message that scores as phishing is thrown away without ever reaching the model, and spam or abusive requests never become tasks. What really needs action becomes a task, the same kind of task the assistant runs on a schedule, and a message that fails the check is tried again at the next pass instead of being lost.

Every finished task leaves a line in a small journal — a minimal history of what the company did — and when you chat with the assistant it knows the open tasks and the last ones closed, so you can ask it how something was handled.

## Reports, law, maps and documents

- **Power BI** with the **PowerBITool** plugin: the assistant drives a real Power BI Desktop model — tables, measures, charts.
- **Legal opinions** with the **LegalAssistantTool** plugin: answers grounded in the Italian civil and criminal codes and the case law that interprets them, with the article text and the exact judgment, and it refuses to cite a norm or a decision that does not exist in its archive.
- **Territory** with the **MapTool** plugin: businesses by category or name, filters, competitors, routes for deliveries and interventions.
- **Your documents** — contracts, invoices, client files, product sheets — stay the archive the assistant answers from; the office tools turn any result into a Word document, an Excel workbook, a PowerPoint deck or a PDF.

The next guide shows the other side of the workplace: the people the assistant works with, in the shared team app.
