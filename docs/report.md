---
title: _Bison_ Project Report
subtitle: ITU BDSA 2026 Group 21
author:
  - "Daniel Ahmadi - daah@itu.dk - GitHub:Daniel9915"
  - "Frederik Groth Termansen - fgte@itu.dk - GitHub:FrederikTermansen"
  - "Rasmus Moses Appel - raap@itu.dk - GitHub:rasmusmappel"
  - "Thor Albert Finn Davis - tald@itu.dk - GitHub:mrthordavis"
  - "Valdemar Hedegaard - vahe@itu.dk - GitHub:vahe-itu, Vralde"
numbersections: true
toc: true
toc-title: Table of Contents
toc-depth: 2
classoption:
  - titlepage
papersize: a4
geometry: margin=2.5cm
fontsize: 11pt
header-includes:
  - \usepackage{float}
  - \floatplacement{figure}{H}
---

# Introduction

This report covers Group 21's Bison application's functionality, structure, sequences, use-cases and processes, it describes the group's teamwork, and the setup required to run the application locally.

**Link to the GitHub repository:** https://github.com/ITU-BDSA2026-GROUP21/Bison

**Link to the deployed application:** https://bdsagroup21bison-cjdtacbagbbkfhd7.swedencentral-01.azurewebsites.net/

# Design and Architecture of Bison

## Domain model

![Domain Model](images/DomainModel.svg)

The domain model consists of six domain classes. The `Author` class inherits from `IdentityUser`, integrating ASP.NET Core Identity into the domain model to support user authentication and account management.

The abstract class `Post` contains the properties shared by `Observation`, `Comment`, and `Proposal`, such as `Text`, `TimeStamp`, and `Author`.

An `Observation` represents a bird sighting and may include a photograph, a license, and a suggested taxonomic classification. Each `Observation` can receive multiple comments and proposals, each proposal specifying a taxonomic classification. The relationships between observations and their associated comments and proposals are modelled as compositions, as neither can exist independently of an `Observation`, and both are deleted if their parent `Observation` is deleted. Both observations and proposals support upvotes through many-to-many associations with authors.

The taxonomic hierarchy is represented through a recursive association on the `Taxon` class, allowing each `Taxon` to have at most one parent and zero or more children. This structure enables observations to be filtered on the public timeline by a `Taxon` and its descendants.

## Architecture - In the small

![Onion Architecture (Zoom in to improve resolution)](images/Architecture_In_the_small.svg)

The structure of the application follows the Onion Architecture, starting with the inner-most components, `Bison.Core` in the domain layer, followed by `Bison.Infrastructure`, ending with `Bison.Razor` in the outer-most layer.

`Bison.Core` is the very center piece of the application. It holds the `Models`, `DTOs`, Database Context, and generally manages `Migrations` as well. With every model's core principles and contents determined and defined - be it an `Observation`, an `Author`, etc. - within the very core of the application, it is ensured that every other layer agrees upon using those exact models.

The next layer contains the `Repositories` - within the `Bison.Infrastructure` package - for `Observations` and `Taxons` that manage the actual data of the database, used to gather the desired data by different criteria, such as `Id`, `Author`, filtering, other data tied to an `Observation`, an amount of `Observations`, and more.

Moving another layer outwards leads to the `Services`, also within the `Bison.Infrastructure` package. These services make use of the repositories to handle most of the user's actions, such as posting, retrieving, or deleting their data. In short, it handles business logic.

In the outer-most layer resides `Bison.Razor`. This part consists of what the user directly interacts with; any page, the taxonDropdown list, and logging in. It then makes use of the Services to fulfill the user's requests.

Separately from the layered structure of the application are the tests, including `Unit`-, `Integration`-, and `E2E` tests. The package that they are contained in depends on all layers of the application, and therefore do not fit neatly within the onion architecture.

## Architecture of deployed application

![Deployment Diagram](images/DeploymentDiagram.svg)

Bison follows a client-server architecture, with a web browser acting as the client and the server-side application hosted on Azure App Service running Linux. Communication between the client and the server takes place over HTTPS.

The application runs on the .NET 8 runtime using ASP.NET Core and the Kestrel web server. The three application projects are deployed as compiled assemblies, namely `Bison.Razor.dll`, `Bison.Infrastructure.dll`, and `Bison.Core.dll`. Razor Pages handles server-side rendering, returning HTML to the client's browser.

The SQLite database and uploaded photographs are stored in the persistent storage provided by Azure, under `/home/data/Bison.db` and `/home/data/uploads`, respectively. This ensures that application data persists across deployments and application restarts.

Bison also supports authentication through GitHub using OAuth 2.0. Both the client and the server communicate with GitHub over HTTPS, with the browser handling user authorization and the server exchanging the authorization code for an access token and retrieving user information through the GitHub API.

## User activities

The following diagrams represent different user scenarios.

### View observations

![View Observation](images/ViewObservation.svg)

The diagram above represents a user viewing an observation. When a user opens the page they will be presented with the public timeline, which is a list of all observations. From here they can click on an individual observation to see the comments, proposals and community consensus (our own feature) linked to it. If they are logged in they can post their own comments and proposals and upvote the observation and other proposals to influence the community consensus.

### Post observation

![Post Observation](images/PostObservation.svg)

The diagram above represents a user posting an observation. The user is first presented with the public timeline containing all observations. From here they can choose taxon filtering to sort the timeline or they can post their own observation. If the user is not logged in they will be redirected to the login/register page where they can log in before being able to post an observation. When the user is logged in they post the observation by typing the observation and pressing share. They can also optionally select a taxon and an image, and must select a license if they uploaded an image.

### Delete account info

![Account Info](images/AccountInfo.svg)

Before a user can delete their account info they have to be registered as a user and be logged in. When a user is signed in they can access their account information in the menu bar. The account information displays a user's personal information (name and email) and a user's observations, comments and proposals. It is also here a user can use the forget me function, which either deletes a user's personal information but keeps their observations, proposals and comments under the name 'Deleted user' or deletes the user's personal information and their observations, proposals and comments.

### User activity diagram

![User Activity Diagram](images/UserActivityDiagram.svg)

The diagram above shows the organization of the different functionalities. If a user is not logged in they can only access the public timeline, the login and the register page. A user can register themselves using GitHub or by creating an account with a name, email and password. When a user has registered they have to login using their newly created account before being able to access the functionalities that require being logged in.

## Sequence of functionality/calls through Bison

![Sequence Diagram (Zoom in to improve resolution)](images/SequenceDiagram.svg)

The sequence diagram illustrates the flow of messages and data through Bison when an unauthenticated user accesses the public timeline.

An HTTP GET request to the root endpoint redirects the browser to `/obs`, where ASP.NET Core invokes `PublicModel.OnGetAsync()`. The available taxon filtering options are then retrieved through `TaxonFilterService` and `TaxonRepository`. The alt fragment shows the two possible paths depending on whether the user has selected a taxon to filter by. If yes, the application fetches all observations from `Bison.db`, and then filters them through our Dafny-verified filtering algorithm. If no, the application fetches the correct page of observations directly. In both cases, the observations are converted into `ReadObservationDTO` objects using `DTOConverter`.

The corresponding observation count is also retrieved to determine the total number of pages. Finally, Razor Pages renders the public timeline and returns the HTML to the browser in an HTTP 200 OK response.

The SQL statements in the diagram are simplified versions of the ones generated by `EF Core`, to save space in the diagram.

## Our own Feature - Upvoting and community consensus

### Description

For our own feature, we implemented an upvoting system that allows authenticated users to express agreement with the taxon suggested in an `Observation` or `Proposal`. The taxon suggested by the most upvoted post is displayed on the observation's detail page as the community consensus taxon. The feature was inspired by the suggestion functionality of iNaturalist.

### Implementation

We extended the domain model with two many-to-many relationships, one between `Author` and `Observation`, and another between `Author` and `Proposal`. Both relationships are represented by a `HashSet<Author>` called `UpVoters` in their respective classes.

When a user clicks the upvote button, their associated `Author` is added to the post's `UpVoters` set. Clicking the button again removes them from the set. This allows users to cast and retract their votes while restricting each user to one upvote per post.

When a user views the detail page of an observation, the vote counts of the observation and its proposals are compared to determine the community consensus taxon. In the event of a tie, the original observation takes precedence over proposals, while ties between proposals are resolved in favour of the most recent proposal.

We extended `ObservationRepository` to handle the persistence and retrieval of upvotes and `ObservationService` to handle the associated business logic, such as calculating which post was the community consensus.

### Interaction with existing features

The upvoting feature integrates with ASP.NET Core Identity through `UserManager<Author>`, allowing the application to identify the authenticated user and determine whether they have already upvoted a particular post.

The community consensus taxon is not stored permanently, but is calculated on each page load, and is displayed separately from the original taxon suggestion of the observation. Consequently, observations on the public timeline are filtered according to the taxon chosen by the original observer, regardless of the community consensus.

The upvoting system also interacts with the _Forget me_ feature. When a user deletes their account, their upvotes are removed through cascade deletion, regardless of whether they choose partial or complete deletion. This ensures that deleted accounts no longer contribute to vote counts.

### Development process and CI/CD

During development, we encountered difficulties establishing the many-to-many relationships between authors and upvotable posts. We initially attempted to define these relationships by adding the `UpVoters` collections to `Observation` and `Proposal`. However, the generated migration did not reflect the intended relationships. We resolved this by explicitly configuring the relationships in `BisonDBContext.OnModelCreating(...)`, resulting in the creation of two join tables, `ObservationUpvotes` and `ProposalUpvotes`. The following migration worked as intended.

The feature was introduced through a single pull request. Our CI workflow automatically verified that the application compiled and that the existing tests passed. Upon merging the pull request into main, our CD workflow automatically built, tested, published, and deployed the application to Azure App Service.

After merging, we discovered that upvotes on observations were incorrectly counted because the `UpVoters` collection was omitted from the query in `ObservationRepository.GetObservationByID(...)`. We resolved this in a subsequent commit by explicitly loading the collection using Entity Framework Core's `Include(...)` method.

We did not implement automated tests alongside the feature. Consequently, successful CI runs provided limited assurance that the feature worked as intended. In hindsight, developing integration tests alongside the feature could have helped us identify the missing `Include(...)` before merging the pull request.

# Process

## Build, test, release, and deployment

![Build, Test, Deploy, Release](images/Build_Test_Deploy_Releasse.svg){height=19cm}

Bison is built, tested, deployed and released using automated GitHub workflows, which are shown in the diagrams above. We have three workflows that uphold the quality and deployment of the Bison application.

- Build and Test is triggered whenever changes are pushed to any branch, or a pull request to main is opened or updated. It runs one job that installs all the necessary tools, verifies and translates the Dafny code, builds the solution and runs all tests. If anything fails, the workflow fails and the pull request is marked as failing.
- Build and Deploy is triggered when changes are pushed to main, for example when a pull request is merged, or when it is started manually. It runs two jobs. The build job does the same as the Build and test workflow, but builds in Release configuration and then publishes the web application as an artifact. The deploy job only runs if the build job succeeds. It downloads the artifact, logs in to Azure and deploys the application to our Azure Web App.
- Release is triggered when a version tag such as v1.0.0 is pushed. It builds and tests the application in the same way as the other workflows, then publishes it for Windows, Linux and macOS, zips each version and attaches the zip files to a new release on GitHub.

## Team work

![Project Board](images/ProjectBoard.PNG)

The figure above shows a screenshot of the group's project board for this application. The screenshot was taken shortly before hand-in. All tasks from the weekly project requirements have been resolved, with 39 items in Done, and nothing is in progress.

The two items left in Todo, #71 "As a user I want locations for observations" and #73 "As a user I want to track a specific bird", were both proposed ideas for the custom feature in week 13. We chose to implement upvotes instead, #74 "As a user I want to agree or disagree with a proposed taxon", so #71 and #73 were never started. They do not reflect unresolved project requirements, but rather possible future extensions of Bison.

All planned features are implemented, but we are aware of the following issues or restrictions.

- The application has no error page, so unhandled exceptions in production result in a 404.
- When a user deletes their account including content, uploaded photos are not removed from the server.
- Registering an account through GitHub may not succeed if an account with the same username as the GitHub account already exists, because the unique username constraint will prevent the new account from being created.

### From issue to merge

![Team Work](images/Teamwork.svg){height=15cm}

The diagram above shows our process from issue to merge. New issues are automatically placed in Todo and labelled for triage. The developer works on a feature branch and opens a pull request, which triggers our build and test workflow. Failed tests or requested changes from the reviewer send the process back to development. Once approved, it is merged into main, which deploys the application to Azure and moves the issue to Done.

## How to make Bison work locally

The following steps describe how to build and run Bison locally from a fresh clone of the repository. All commands use Bash syntax, and may differ slightly depending on your OS/terminal.

1. **Install the prerequisites.** Ensure that the .NET 8 SDK and the Z3 theorem prover are installed and available on your PATH.
2. **Obtain the source code.** Clone the repository using Git, or download and extract it as a ZIP file. Navigate to the repository's root directory.

   ```bash
   git clone https://github.com/ITU-BDSA2026-GROUP21/Bison.git
   cd Bison
   ```

3. **Restore the local .NET tools.** This installs the version of Dafny that is specified in the project's tool manifest, which is the one we've used during the project.

   ```bash
   dotnet tool restore
   ```

4. **Translate the Dafny implementation into C#.** The generated C# code is not tracked by Git and must be generated locally.

   ```bash
   dotnet dafny translate cs \
       --include-runtime \
       --output src/Bison.Infrastructure/Dafny/Generated/TaxonFilter \
       src/Bison.Infrastructure/Dafny/TaxonFilter.dfy
   ```

5. **Configure the application secrets.** Navigate to the Razor project and configure the credentials required for database seeding and GitHub authentication.
   The credentials for the two lecturer accounts are specified in section 1.a of the Week 10 project guide. We have chosen to not expose them here as an exercise in good security practices. To enable GitHub authentication, create an OAuth App using your own GitHub account and the following settings.
   - **Application name:** Bison (Local)
   - **Homepage URL:** `http://localhost:5273`
   - **Authorization callback URL:** `http://localhost:5273/signin-github`

   After registering the application, generate a client secret and use it alongside the provided client ID in the following commands.

   ```bash
   cd src/Bison.Razor
   dotnet user-secrets set "Seeding:Eduard:Email" "<email>"
   dotnet user-secrets set "Seeding:Eduard:Password" "<password>"
   dotnet user-secrets set "Seeding:Debasmita:Email" "<email>"
   dotnet user-secrets set "Seeding:Debasmita:Password" "<password>"
   dotnet user-secrets set "authentication:github:clientId" "<client-id>"
   dotnet user-secrets set "authentication:github:clientSecret" "<client-secret>"
   ```

6. **Restore dependencies and build the application** from the repository root.

   ```bash
   cd ../..
   dotnet restore Bison.sln
   dotnet build Bison.sln
   ```

7. **Start the application.**

   ```bash
   dotnet run --project src/Bison.Razor
   ```

8. **Open the application** by navigating to `http://localhost:5273` in a browser. On the first startup, Bison automatically creates and seeds a local SQLite database. The browser should display the public timeline containing the seeded observations.
   The application can be stopped by pressing `Ctrl + C`.

## How to run test suite locally

The following steps describe how to execute Bison's automated test suite locally. Here we assume you have completed the necessary steps from the previous section to run the application. All commands are executed from the repository root.

1. **Install PowerShell 7.** Ensure that PowerShell 7 is installed and available on your PATH, as it is required to execute the Playwright installation script.
2. **Build the solution.** This also generates the Playwright installation script required to run E2E tests.

   ```bash
   dotnet build Bison.sln
   ```

3. **Install the Playwright browsers and their dependencies.**

   ```bash
   pwsh test/Bison.Tests/bin/Debug/net8.0/playwright.ps1 install --with-deps
   ```

4. **Execute the test suite.**

   ```bash
   dotnet test Bison.sln
   ```

5. **Inspect the test results.** Upon completion, the terminal displays a summary of the passed, failed, and skipped tests.

The integration and end-to-end tests automatically start an isolated instance of Bison using a temporary SQLite database. Ensure that port `5274` is available, since that's the port the test server is listening on. No application secrets or manually running instance are required.

### Test suite

Bison's test suite is organized into three different categories:

- **Unit tests (xUnit)** cover taxonomic relationships and filtering, DTO conversion, image validation and account deletion.
- **Integration tests (NUnit)** verify interactions between application components, including the persistence and retrieval of observations, comments and proposals, account deletion, access restrictions and the isolation of personal account information.
- **End-to-end tests (Playwright and NUnit)** simulate user interactions through a browser, including viewing the public timeline, logging in and submitting observations, comments and proposals.

### Limitations of the test suite

We prioritized finishing the functionality of each week's requirements before the next week's requirements were released which sometimes meant that automated testing was postponed during some weeks, and some, even until the end of the project.

Due to this time constraint of our own making, we prioritised testing the core functionality of Bison and operations involving the persistence and deletion of user data. Therefore, some functionality has limited test coverage. This includes pagination, upvote handling, determining the most upvoted taxon and the complete image upload workflow. GitHub authentication is disabled in the testing environment and is therefore excluded from testing.
Additionally, we did not implement any non-functional testing such as accessibility testing with Axe.

# Ethics

## License

We chose the MIT License for our Bison application. As Bison was developed as a university project, we consider it beneficial for others to be able to study, modify, and build upon our implementation with minimal restrictions. Additionally, since Bison is based on/inspired by iNaturalist, we believe it is appropriate to extend the same opportunity for others to draw inspiration from, and build upon, our work.

Photographs uploaded to the deployed version of the application by users, are licensed separately under a Creative Commons license selected by the uploaders, and therefore not under the MIT License of the application.

## Use of LLMs

**LLMs used:**

- Claude Code
- ChatGPT

**How and when they were used:**
During the project, we strived to use LLMs as little as possible. Whenever a feature had to be implemented, we always attempted to fully implement it ourselves first. If any issues then arose due to either lacking knowledge of a library, or in case of bugs we could not find a solution to ourselves, we asked LLMs to take a look at the snippet we had issues with, and give feedback, so we could resolve them ourselves.

**How we validated the suggestions:**
We validated the LLMs responses by being critical towards the answers it gave and by using it as a last resort so we already had a good idea of what a possible solution or bugfix would look like. We also made sure to prompt it specifically not to give us the answer but instead to give us feedback and guide us in the right direction, so we were less dependent on the LLM.

**How helpful responses were:**
The quality of the responses varied since the LLMs didn't have access to the context of the project and were mostly only given access to small code snippets and not the entire codebase. This also contributed to us taking a critical stance on the responses, since it was often missing context. But for the most part the responses contained useful information we could use or draw inspiraiton from.

**Impact on productivity:**
We know using LLMs is a quick solution to take the easy way out and we would rather try to resolve problems ourselves so we could learn from solving them, since we believe the learning outcome from solving it on your own is bigger. Therefore consulting LLMs was always a last resort, but sometimes when TA's weren't avaliable or if we had been stuck for a long time we would use LLMs to progress.
