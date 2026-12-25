---
description: Keep Stoll working when a room enables Matrix encryption, even after the container loses its session store.
status: deferred
---

# Encrypted rooms for Stoll

Stoll should keep responding to the same triggers if a room it already belongs to enables encryption. An operator provisions encryption once. After that, the bot should be able to verify a new device without a GUI or manual approval.

Current rooms work without encryption. Revisit this before enabling encryption in one of them. Room membership, invite handling, triggers and conversation history stay as they are. RSMatrix already provides the required SDK calls. No SDK or Desktop changes are planned.

## Provisioning

Stop the running bot so it releases the session store. Run `dotnet Stoll.dll --reset-encryption` interactively with the same configuration and store. Show the account ID and consequences before asking for explicit confirmation. Resetting replaces the account's encryption identity and key backup. It can make older encrypted history inaccessible, invalidate other devices' verification and cause contacts to see identity-change warnings.

For an existing identity with no usable recovery key or verified device, call `ResetEncryptionAsync` with the account password. If the account has no identity yet (`AccountNotSetUp`), use `SetUpEncryptionAsync` instead. Refuse to run without an interactive terminal. Write the returned key only to the operator's terminal, never to application logs, Seq or captured container output. Exit without starting the message loop.

Save the key in a password manager and supply it as `MATRIX_RECOVERY_KEY` through the deployment's secret configuration, independently of the session store. Never put the value in Git. If a usable recovery key already exists, skip provisioning.

## Normal startup

Keep the existing resume-first flow. Pass the optional recovery key to both `ResumeAsync` and `LoginAsync`. Keep the device display name and omit the fixed device ID on fresh login. A lost store means lost device keys, and the server may still associate the old device ID with its previous keys.

- An intact verified session resumes without replacing its identity.
- With an empty store, log in with the password. RSMatrix uses the recovery key to verify the new device under the same account identity.
- With no recovery key configured, preserve today's behavior. Plaintext rooms still work.
- With a key configured, require `EncryptionState.Operational` after connecting. A wrong key can throw; other verification failures can leave a connected but unverified client. Report either clearly and exit with a nonzero status. Never reset encryption automatically.

## Implementation and checks

- [x] Log `EncryptionState` and `HasRecoveryKey` after connecting. The latter reports server configuration, not whether the operator has a copy.
- [ ] Add optional configuration in `src/Stoll/Config.cs`. The current loader requires every entry in `EnvVar`.
- [ ] Add the explicit provisioning path in `src/Stoll/Program.cs` and update connection handling in `src/Stoll/StollService.cs`. Terminal startup errors currently get logged and swallowed.
- [ ] Test provisioning and recovery with a disposable account. Verify encrypted replies, restart with the same store, then start with an empty store and the same recovery key. Check that the device ID changes and the account identity stays the same.
- [ ] Check missing and incorrect keys, noninteractive provisioning and unchanged plaintext behavior. Confirm that logs never contain the recovery key.
