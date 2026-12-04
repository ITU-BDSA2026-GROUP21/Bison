# Bison

Bison application for BDSA course at the IT University of Copenhagen.

Developed by Group 21, autumn 2026.

## Internal instructions for running on a fresh clone

### To run the project

- If you already have a Bison.db file in Bison.Razor, delete it, to make sure the database follows the latest migration.
- Make sure you have Z3 installed. Instructions are on learnit. (Week 6 on the BDSA course page.)
- Make sure to run, FROM THE REPO ROOT, "dotnet tool restore" to make sure that Dafny is available as a tool
- Make sure to run, FROM THE REPO ROOT, "dotnet dafny translate cs --include-runtime --output src/Bison.Infrastructure/Dafny/Generated/TaxonFilter src/Bison.Infrastructure/Dafny/TaxonFilter.dfy" to make sure that the dafny code is translated on your machine, as it isn't tracked by git.
- Make sure to set the user secrets for Eduard and Debasmita's Emails and Passwords, and Github Oauth:
  - In Bison.Razor, run this command 6 times: dotnet user-secrets set "KEY" "VALUE"
  - The 4 keys are:
    1. "Seeding:Eduard:Email"
    2. "Seeding:Eduard:Password"
    3. "Seeding:Debasmita:Email"
    4. "Seeding:Debasmita:Password"
    5. "authentication:github:clientId"
    6. "authentication:github:clientSecret"
  - The values for the first 4 keys can be found in section 1.a of the week 10 project guide.
  - The value for the Github clientId can be found in the repository on github.
  - The value for the Github clientSecret can be found by contacting Frederik Termansen, or by creating a new one in the repository.

### To test the project

You must be able to run and build the project, so follow the steps in the above section first.
Otherwise, there is only one extra thing you need to do to be able to run tests:

- Make sure you have powershell 7 installed, and are using that as your terminal.
- Navigate to test/Bison.Tests
- Then run this command: "pwsh bin/Debug/net8.0/playwright.ps1 install --with-deps"
- This will install the necessary playwright browsers, so that E2E tests can be run.

## Azure deployment guide

For the team: If you want to manually deploy our application on your own azure account, run these commands from Bison.Razor

- Config deploy building tools "az webapp config appsettings delete -g our-resource-group -n our-app-name --setting-names SCM_DO_BUILD_DURING_DEPLOYMENT"
- Deployment command "az webapp deploy -g our-resource-group -n our-app-name --src-path ../../app.zip --type zip"
- The Azure application will not work without setting up the Eduard and Debasmita secrets in the portal. Use the syntax "Seeding\_\_Eduard\_\_Email" instead of colons.
