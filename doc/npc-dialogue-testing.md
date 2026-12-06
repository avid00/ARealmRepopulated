# NPC dialogue prototype

This feature is client-side and does not enable native actor targeting.

## Test procedure

1. Build and test the solution with the existing .NET workflow. Load the resulting plugin as a development plugin, keeping the standard plugin disabled.
2. Add a question and answer to a scenario actor in its Dialogue tab, save and reload the scenario.
3. Approach the stationary actor within four yalms and type `/arrp talk`. Select the actor and ask the question.
4. Confirm that the expected response appears and that the scenario continues normally.
5. Walk out of range, let the actor despawn, reload the scenario, and change zones. Verify that the actor or conversation is no longer available.
6. Check that existing scenarios with no dialogue still load normally and that moving actors do not appear in the dialogue list.

Compilation and in-game behavior must be verified before merging or distributing this prototype.
