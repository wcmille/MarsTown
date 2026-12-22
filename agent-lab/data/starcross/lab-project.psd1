# Starcross's own arguments to the agent-lab scripts, kept once here (parameter name = value).
# A script that reads this file (qwen-bva.ps1 so far, through Set-LabProjectDefaults in lab-paths.ps1) takes each value
# its caller left out; an argument on the command line always wins.
@{
    # Model-written tests must never open the graphics card, and a hung row must end.
    ChildEnvironment   = @{ STARCROSS_NO_GPU = '1'; STARCROSS_TEST_HANG_TIMEOUT = '2m' }
    ExcludeSource      = @('src/Starcross.App/*', 'src/Starcross.Compute.Gpu/*')
    ExcludeTestProject = @('Starcross.App.Tests')
    ProjectDescription = 'an astrophotography stacking program'
}
