// Copyright (c) 2026 Thomas Guenther
//
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.
//
// See the "License" section in README.md for details.

#include "public.sdk/source/main/pluginfactory.h"
#include "pluginterfaces/vst/ivstaudioprocessor.h"

Steinberg::FUnknown* createNothing(void*) { return nullptr; }
BEGIN_FACTORY("Plugin Atlas Test", "https://example.invalid", "test@example.invalid", 0)
DEF_CLASS2(INLINE_UID(0x12345678, 0x12345678, 0x12345678, 0x12345678),
    PClassInfo::kManyInstances, kVstAudioEffectClass, "Test \"EQ\"", 0, "Fx|EQ", "1.2.3", "VST 3.8.1", createNothing)
DEF_CLASS_W2(INLINE_UID(0x22345678, 0x12345678, 0x12345678, 0x12345678),
    PClassInfo::kManyInstances, kVstAudioEffectClass, u"Test Synth Ä", 0, "Instrument|Synth",
    u"Plugin Atlas Test", u"2.0.0", u"VST 3.8.1", createNothing)
DEF_CLASS(INLINE_UID(0x32345678, 0x12345678, 0x12345678, 0x12345678),
    PClassInfo::kManyInstances, "Component Controller Class", "Internal controller", createNothing)
END_FACTORY
